open System
open System.Collections.Generic
open Browser.Dom
open Browser.Types
open Fable.Core

type Post =
    {| text: string
       rarity: string
       dirt: int
       sources: int[] |}

[<Emit("fetch($0).then(r => { if (!r.ok) throw new Error('HTTP ' + r.status); return r.json(); }).then($1).catch($2)")>]
let loadJson (url: string) (onOk: string[][] -> unit) (onError: obj -> unit) : unit = jsNative

[<Emit("navigator.clipboard.writeText($0).then($1)")>]
let copyText (text: string) (onDone: unit -> unit) : unit = jsNative

// localStorage はプライベートモードや容量不足で例外になることがあるので、失敗は戻り値で扱う
[<Emit("(() => { try { const v = JSON.parse(localStorage.getItem('favorites')); return Array.isArray(v) ? v.filter(x => x && typeof x.text === 'string') : []; } catch { return []; } })()")>]
let loadFavorites () : Post[] = jsNative

[<Emit("(() => { try { localStorage.setItem('favorites', JSON.stringify($0)); return true; } catch { return false; } })()")>]
let saveFavorites (posts: Post[]) : bool = jsNative

// 図鑑は投稿の本文で保存する(posts.txt を編集して番号がずれても壊れないように)
[<Emit("(() => { try { const v = JSON.parse(localStorage.getItem('zukan')); return Array.isArray(v) ? v.filter(x => typeof x === 'string') : []; } catch { return []; } })()")>]
let loadZukan () : string[] = jsNative

[<Emit("(() => { try { localStorage.setItem('zukan', JSON.stringify($0)); return true; } catch { return false; } })()")>]
let saveZukan (texts: string[]) : bool = jsNative

let element id = document.getElementById id
let button = element "generate" :?> HTMLButtonElement
let results = element "results"
let status = element "status"
let historyTab = element "historyTab" :?> HTMLButtonElement
let favoritesTab = element "favoritesTab" :?> HTMLButtonElement
let zukanTab = element "zukanTab" :?> HTMLButtonElement

let [<Literal>] HistorySize = 20
let [<Literal>] SampleSize = 3000

/// 入力欄の値を範囲内の整数にして、欄の表示もそろえる
let readNumber id fallback minimum maximum =
    let input = element id :?> HTMLInputElement

    let value =
        match Int32.TryParse input.value with
        | true, v -> min maximum (max minimum v)
        | _ -> fallback

    input.value <- string value
    value

// 出力の履歴とお気に入り(どちらも新しい順)
let mutable history: Post list = []
let mutable favorites = List.ofArray (loadFavorites ())

type Tab =
    | History
    | Favorites
    | Zukan

let mutable tab = History

// 図鑑。corpus は読み込み後に入る(重複を除いた元の投稿)
let mutable corpus: string[] = [||]
let found = HashSet<string>(loadZukan ())

let foundCount () =
    corpus |> Array.sumBy (fun text -> if found.Contains text then 1 else 0)

let entryName (index: int) = sprintf "No.%04d" (index + 1)

let isFavorite (post: Post) =
    favorites |> List.exists (fun f -> f.text = post.text)

let newButton (className: string) (label: string) =
    let b = document.createElement "button" :?> HTMLButtonElement
    b.``type`` <- "button"
    b.className <- className
    b.textContent <- label
    b

let dirtLabels = [| "清潔"; "うす汚れ"; "激汚" |]

/// 元ネタ1件分の表示
let entry (index: int) =
    let block = document.createElement "div"
    block.className <- "entry"
    let name = document.createElement "b"
    name.textContent <- entryName index
    let body = document.createElement "p"
    body.textContent <- corpus[index]
    block.appendChild name |> ignore
    block.appendChild body |> ignore
    block

/// 図鑑の一覧。まだ出ていない番号は、連続する範囲をまとめて ？？？ にする
let renderZukan () =
    let addItem (className: string) (child: HTMLElement) =
        let item = document.createElement "li"
        item.className <- className
        item.appendChild child |> ignore
        results.appendChild item |> ignore

    let addUnknown first last =
        let label = document.createElement "span"

        label.textContent <-
            if first = last then sprintf "%s ？？？" (entryName first)
            else sprintf "%s〜%s ？？？" (entryName first) (entryName last)

        addItem "unknown" label

    let mutable unknownFrom = -1

    for i in 0 .. corpus.Length - 1 do
        if found.Contains corpus[i] then
            if unknownFrom >= 0 then addUnknown unknownFrom (i - 1)
            unknownFrom <- -1
            addItem "known" (entry i)
        elif unknownFrom < 0 then
            unknownFrom <- i

    if unknownFrom >= 0 then addUnknown unknownFrom (corpus.Length - 1)

/// 今のタブの中身を描き直す
let rec render () =
    results.textContent <- ""

    match tab with
    | Zukan -> renderZukan ()
    | _ ->
        let posts = if tab = Favorites then favorites else history

        for post in posts do
            results.appendChild (card post) |> ignore

    favoritesTab.textContent <- sprintf "お気に入り(%d)" favorites.Length
    zukanTab.textContent <- sprintf "図鑑(%d/%d)" (foundCount ()) corpus.Length

    for button, own in [ historyTab, History; favoritesTab, Favorites; zukanTab, Zukan ] do
        button.setAttribute ("aria-pressed", (if tab = own then "true" else "false"))

and card (post: Post) =
    let item = document.createElement "li"
    let level = Score.dirtLevel post.dirt
    item.className <- sprintf "dirt%d" level

    let badges = document.createElement "div"
    badges.className <- "badges"
    let rarity = document.createElement "span"
    rarity.className <- "rarity " + post.rarity
    rarity.textContent <- post.rarity
    let dirt = document.createElement "span"
    dirt.textContent <- sprintf "汚さ %d・%s" post.dirt dirtLabels[level]
    badges.appendChild rarity |> ignore
    badges.appendChild dirt |> ignore

    let body = document.createElement "p"
    // 本文は textContent で入れる(HTMLとして解釈させない)
    body.textContent <- post.text

    let actions = document.createElement "div"
    actions.className <- "actions"
    let saved = isFavorite post
    let favorite = newButton "favorite" (if saved then "★ 保存済み" else "☆ お気に入り")

    favorite.onclick <- fun _ -> toggleFavorite post

    let copy = newButton "copy" "コピー"
    copy.onclick <- fun _ -> copyText post.text (fun () -> copy.textContent <- "コピーした")
    actions.appendChild favorite |> ignore
    actions.appendChild copy |> ignore

    item.appendChild badges |> ignore
    item.appendChild body |> ignore

    // 元ネタは生成した直後の出力にだけ付く(お気に入りには保存しない)
    if not (isNull (box post.sources)) && post.sources.Length > 0 then
        let details = document.createElement "details"
        let summary = document.createElement "summary"
        summary.textContent <- sprintf "元ネタ %d件" post.sources.Length
        details.appendChild summary |> ignore

        for index in post.sources do
            details.appendChild (entry index) |> ignore

        item.appendChild details |> ignore

    item.appendChild actions |> ignore
    item

and toggleFavorite (post: Post) =
    // 別のタブで保存した分を消さないように、読み直してから変更する
    favorites <- List.ofArray (loadFavorites ())

    let updated =
        if isFavorite post then
            favorites |> List.filter (fun f -> f.text <> post.text)
        else
            {| post with sources = [||] |} :: favorites

    if saveFavorites (Array.ofList updated) then
        favorites <- updated
        status.textContent <- ""
    else
        status.textContent <- "お気に入りを保存できませんでした"

    render ()

let showTab selected =
    tab <- selected
    (element "output").scrollTop <- 0.0
    render ()

historyTab.onclick <- fun _ -> showTab History
favoritesTab.onclick <- fun _ -> showTab Favorites
zukanTab.onclick <- fun _ -> showTab Zukan
render ()

let start (posts: string[][]) =
    let texts = posts |> Array.map (String.concat "")
    let originals = HashSet<string> texts
    corpus <- texts |> Array.filter (fun t -> t <> "") |> Array.distinct
    // 参照する語数ごとのモデルは、初めて使うときに作る
    let models = Dictionary<int, Dictionary<string, ResizeArray<string>>>()
    // レア度の区切りを決めるための点数の分布。語数と最大文字数の組ごとに作る
    let distributions = Dictionary<string, float[]>()
    let shown = HashSet<string>()
    let rng = Random()

    /// 原文の丸写しでない文を1件作り、点数を付ける
    let sample order maxLength =
        let text, surprise = Markov.generate order maxLength rng models[order]

        if text <> "" && not (originals.Contains text) then
            Some(text, surprise + Score.bonus text)
        else
            None

    let distribution order maxLength =
        let key = sprintf "%d:%d" order maxLength

        if not (distributions.ContainsKey key) then
            let scores =
                Seq.init SampleSize (fun _ -> sample order maxLength)
                |> Seq.choose (Option.map snd)
                |> Array.ofSeq

            distributions[key] <- Array.sort scores

        distributions[key]

    /// 表示済みの文を避けて1件作る
    let rec next order maxLength tries =
        match sample order maxLength with
        | Some(text, score) when shown.Add text ->
            let samples = distribution order maxLength

            Some
                {| text = text
                   rarity = Score.rarity samples score
                   dirt = Score.dirt text
                   sources = Array.ofList (Sources.find rng corpus text) |}
        | _ when tries > 1 -> next order maxLength (tries - 1)
        | _ -> None

    button.onclick <-
        fun _ ->
            let count = readNumber "count" 1 1 HistorySize
            let order = readNumber "order" 2 1 3
            let maxLength = readNumber "maxLength" 280 10 1000

            if not (models.ContainsKey order) then
                models[order] <- Markov.buildModel order posts

            let made = List.init count (fun _ -> next order maxLength 100) |> List.choose id
            history <- List.truncate HistorySize (List.rev made @ history)

            // 図鑑に登録する。別のタブで集めた分を消さないように、読み直してから足す
            for text in loadZukan () do
                found.Add text |> ignore

            let before = foundCount ()

            for post in made do
                for index in post.sources do
                    found.Add corpus[index] |> ignore

            let gained = foundCount () - before

            status.textContent <-
                if gained > 0 && not (saveZukan (Array.ofSeq found)) then "図鑑を保存できませんでした"
                elif made.Length < count then sprintf "新しい文は %d 件しか出ませんでした" made.Length
                elif gained > 0 then sprintf "新しい元ネタを %d件 掘り当てた" gained
                else ""

            // 新しい結果が見えるように、出力のタブの先頭に戻す
            showTab History

    button.disabled <- false
    status.textContent <- ""
    render ()

loadJson "corpus.json" start (fun e -> status.textContent <- "読み込みに失敗しました: " + string e)
