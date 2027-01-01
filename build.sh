#!/usr/bin/env bash
# site/ に公開用の静的ファイル一式を作る
set -euo pipefail
cd "$(dirname "$0")"

rm -rf site
mkdir -p site
cp static/* site/
dotnet run --project builder -c Release -- posts.txt site/corpus.json
dotnet tool restore
dotnet fable app -o site/js
# Fable が置く .gitignore は公開物には不要
find site -name .gitignore -delete
# 更新後に古い CSS や JS がキャッシュから使われないように、URL にバージョンを付ける
v=$(date +%s)
sed -i "s|href=\"style.css\"|href=\"style.css?v=$v\"|; s|src=\"js/App.js\"|src=\"js/App.js?v=$v\"|" site/index.html
