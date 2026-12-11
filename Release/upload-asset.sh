#!/usr/bin/env bash
# Upload additional platform builds to an existing PicPair GitHub release.
set -euo pipefail
cd "$(dirname "$0")/.."
REPO=Dev-GiaPhu/PicPair
TAG=${1:?Usage: Release/upload-asset.sh v1.x file...}
shift
[ "$#" -gt 0 ] || { echo "Provide at least one asset."; exit 1; }
TOKEN=${GITHUB_TOKEN:-$(printf 'protocol=https\nhost=github.com\n\n' | git credential fill | sed -n 's/^password=//p')}
API=https://api.github.com/repos/$REPO
AUTH=(-H "Authorization: Bearer $TOKEN" -H "Accept: application/vnd.github+json")
RELEASE=$(curl -fsS "${AUTH[@]}" "$API/releases/tags/$TAG")
ID=$(RELEASE_JSON="$RELEASE" python -c 'import json,os; print(json.loads(os.environ["RELEASE_JSON"])["id"])')
UPLOAD=https://uploads.github.com/repos/$REPO/releases/$ID/assets
for FILE in "$@"; do
  [ -f "$FILE" ] || { echo "Missing asset: $FILE"; exit 1; }
  NAME=$(basename "$FILE")
  case "$NAME" in
    *.apk) TYPE=application/vnd.android.package-archive ;;
    *.zip) TYPE=application/zip ;;
    *.ipa) TYPE=application/octet-stream ;;
    *.json) TYPE=application/json ;;
    *) TYPE=application/octet-stream ;;
  esac
  curl -fsS -o /dev/null -w "$NAME: %{http_code}\n" "${AUTH[@]}" -H "Content-Type: $TYPE" \
    --data-binary "@$FILE" "$UPLOAD?name=$NAME"
done
echo "Uploaded assets to https://github.com/$REPO/releases/tag/$TAG"
