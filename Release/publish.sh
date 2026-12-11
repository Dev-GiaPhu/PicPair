#!/usr/bin/env bash
# Uploads Builds/Android/PicPair.apk + version.json as a new GitHub release (after PicPair > Build > Android Release).
# Phones running the game see it on next launch. Uses the GitHub login saved in git (git credential).
set -euo pipefail
cd "$(dirname "$0")/.."
REPO=Dev-GiaPhu/PicPair
CODE=$(tr -d '[:space:]' < Release/version.txt)
TAG="v1.$CODE"
[ -f Builds/Android/PicPair.apk ] && [ -f Builds/Android/version.json ] || { echo "Build the release first."; exit 1; }
grep -q "\"code\": $CODE," Builds/Android/version.json || { echo "version.json does not match Release/version.txt"; exit 1; }
TOKEN=${GITHUB_TOKEN:-$(printf 'protocol=https\nhost=github.com\n\n' | git credential fill | sed -n 's/^password=//p')}
API=https://api.github.com/repos/$REPO
AUTH=(-H "Authorization: Bearer $TOKEN" -H "Accept: application/vnd.github+json")
BRANCH=$(git rev-parse --abbrev-ref HEAD)
NOTES_VI=$(sed -n '1p' Release/notes.txt 2>/dev/null | tr -d '\r' | tr -d '"' | tr -d '\\' || true)
NOTES_EN=$(sed -n '2p' Release/notes.txt 2>/dev/null | tr -d '\r' | tr -d '"' | tr -d '\\' || true)
BODY="PicPair $TAG | Android | version 1.$CODE | $NOTES_VI | $NOTES_EN"
PAYLOAD=$(TAG="$TAG" BRANCH="$BRANCH" BODY="$BODY" python3 -c 'import json,os; print(json.dumps({"tag_name":os.environ["TAG"],"target_commitish":os.environ["BRANCH"],"name":"PicPair "+os.environ["TAG"]+" (Android)","body":os.environ["BODY"],"make_latest":"true"}))')
RESP=$(curl -sS "${AUTH[@]}" -X POST "$API/releases" \
  -d "$PAYLOAD")
ID=$(printf '%s' "$RESP" | sed -n 's/^  "id": \([0-9]*\),$/\1/p' | head -n 1)
[ -n "$ID" ] || { echo "Could not create the release:"; echo "$RESP"; exit 1; }
UP=https://uploads.github.com/repos/$REPO/releases/$ID/assets
curl -sS -o /dev/null -w "apk: %{http_code}\n" "${AUTH[@]}" -H "Content-Type: application/vnd.android.package-archive" \
  --data-binary @Builds/Android/PicPair.apk "$UP?name=PicPair.apk"
curl -sS -o /dev/null -w "version.json: %{http_code}\n" "${AUTH[@]}" -H "Content-Type: application/json" \
  --data-binary @Builds/Android/version.json "$UP?name=version.json"
echo "Released $TAG: https://github.com/$REPO/releases/tag/$TAG"
