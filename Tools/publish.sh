#!/bin/sh
# Build/Web を gh-pages ブランチへ反映する。使い方: sh Tools/publish.sh "版の説明"
set -e
cd "$(dirname "$0")/.."; root=$(pwd); dir=$(mktemp -d); url=$(git remote get-url origin)
git clone -q --depth 1 -b gh-pages "$url" "$dir"
cd "$dir"; git config core.autocrlf false; git rm -rq --cached .; rm -rf Build index.html
cp -r "$root/Build/Web/." .; rm -f unity-build.provenance.json; touch .nojekyll
# 端末に残った古いファイルと混ざらないよう、中身から作った印を読み込み先に付ける
v=$(cat Build/* | sha1sum | cut -c1-8)
sed -i -E "s#(Build/Web\.[A-Za-z.]+)'#\1?v=$v'#g" index.html
test "$(grep -oE "\?v=$v" index.html | wc -l)" = 4
git add -A; git commit -q -m "${1:-Web版を更新}

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
git push -q origin gh-pages; echo "公開: $v"; cd "$root"; rm -rf "$dir"
