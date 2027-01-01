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
