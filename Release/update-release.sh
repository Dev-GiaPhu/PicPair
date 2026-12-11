#!/usr/bin/env bash
# Update the current release metadata as each platform build is added.
set -euo pipefail
cd "$(dirname "$0")/.."
REPO=Dev-GiaPhu/PicPair
TAG=${1:?Usage: Release/update-release.sh v1.x "platform list"}
PLATFORMS=${2:?Provide the platforms currently attached to this release.}
CODE=$(tr -d '[:space:]' < Release/version.txt)
TOKEN=${GITHUB_TOKEN:-$(printf 'protocol=https\nhost=github.com\n\n' | git credential fill | sed -n 's/^password=//p')}
API=https://api.github.com/repos/$REPO
AUTH=(-H "Authorization: Bearer $TOKEN" -H "Accept: application/vnd.github+json")
RELEASE=$(curl -fsS "${AUTH[@]}" "$API/releases/tags/$TAG")
ID=$(RELEASE_JSON="$RELEASE" python -c 'import json,os; print(json.loads(os.environ["RELEASE_JSON"])["id"])')
PAYLOAD=$(TAG="$TAG" CODE="$CODE" PLATFORMS="$PLATFORMS" python -c 'import json,os,pathlib; lines=pathlib.Path("Release/notes.txt").read_text(encoding="utf-8").splitlines(); vi=lines[0] if lines else ""; en=lines[1] if len(lines)>1 else ""; tag=os.environ["TAG"]; code=os.environ["CODE"]; platforms=os.environ["PLATFORMS"]; body="PicPair "+tag+" — phiên bản 1."+code+" (build "+code+")\n\nNền tảng / Platforms: "+platforms+"\n\n### Cập nhật\n"+vi+"\n\n### What\x27s new\n"+en; print(json.dumps({"name":"PicPair "+tag+" ("+platforms+")","body":body,"make_latest":"true"}))')
curl -fsS -o /dev/null -w "Release metadata: %{http_code}\n" "${AUTH[@]}" -X PATCH -d "$PAYLOAD" "$API/releases/$ID"
echo "Updated https://github.com/$REPO/releases/tag/$TAG"
