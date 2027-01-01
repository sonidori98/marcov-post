# マルコフ投稿ジェネレーター

`posts.txt`(1行に1件、JSON文字列)から、単語単位のマルコフ連鎖で文を生成する静的Webアプリ。

出力には、レア度(選んだ語の意外さ + 特徴ボーナス)と汚さ(言葉・叫び・文の壊れ具合)が付く。
採点の基準は `shared/Score.fs`。お気に入りと元ネタ図鑑(`shared/Sources.fs`)はブラウザの localStorage に保存する。

## 手元で動かす

```sh
./build.sh
python3 -m http.server -d site 8000   # http://localhost:8000
```

## 公開する

1. このフォルダの中身を GitHub リポジトリの直下として `main` に push する
2. リポジトリの Settings → Pages → Source を **GitHub Actions** にする

公開すると `corpus.json` から元の投稿をすべて復元できる。見せたくない投稿は `posts.txt` から消してから push する。
