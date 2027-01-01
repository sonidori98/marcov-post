// posts.txt を MeCab で分かち書きして、ブラウザが読む JSON を作る
open System
open System.IO
open System.Text.Json
open System.Text.RegularExpressions
open MeCab

// URLとハッシュタグは MeCab に渡さず、丸ごと1トークンにする(かっこで囲むと Split の結果に残る)
let special = Regex @"((?:https?://)?[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}/[!-~]*|[#＃][\w]+)"

/// MeCab で単語に分割する。単語の前の空白は単語側に含めて残す
let splitWords (tagger: MeCabTagger) (text: string) =
    let mutable pos = 0

    [| for node in tagger.ParseToNodes text do
           if node.Stat <> MeCabNodeStat.Bos && node.Stat <> MeCabNodeStat.Eos then
               let next = text.IndexOf(node.Surface, pos, StringComparison.Ordinal) + node.Surface.Length
               yield text[pos .. next - 1]
               pos <- next |]

/// 投稿をトークン列にする。改行もトークンとして扱う
let tokenize (tagger: MeCabTagger) (post: string) =
    [| for i, line in Seq.indexed (post.Split '\n') do
           if i > 0 then
               yield "\n"

           // Split の結果は、奇数番目がURL・ハッシュタグになる
           for j, part in Seq.indexed (special.Split line) do
               if j % 2 = 1 then yield part
               elif part <> "" then yield! splitWords tagger part |]

[<EntryPoint>]
let main argv =
    match argv with
    | [| input; output |] ->
        use tagger = MeCabTagger.Create()

        let posts =
            File.ReadLines input
            |> Seq.filter (String.IsNullOrWhiteSpace >> not)
            |> Seq.map (fun line -> tokenize tagger (JsonSerializer.Deserialize<string> line))
            |> Seq.toArray

        if posts.Length = 0 then
            failwith "コーパスが空です"

        File.WriteAllText(output, JsonSerializer.Serialize posts)
        printfn "%d 件を %s に書き出しました" posts.Length output
        0
    | _ ->
        eprintfn "使い方: Builder <posts.txt> <corpus.json>"
        1
