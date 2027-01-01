/// 出力の材料になった元の投稿(元ネタ)を特定する
module Sources

open System

/// この文字数以上つながって一致した部分を、元ネタとして数える
let [<Literal>] MinMatch = 6

/// text の中に使われている元の投稿の番号を返す。
/// 一致する投稿が複数ある断片は、その中から1件を選ぶ
let find (rng: Random) (posts: string[]) (text: string) =
    let found = ResizeArray<int>()

    let add i =
        if not (found.Contains i) then found.Add i

    let containing (part: string) (candidates: int[]) =
        candidates |> Array.filter (fun i -> posts[i].Contains part)

    let all = Array.init posts.Length id
    let mutable start = 0

    while start + MinMatch <= text.Length do
        let mutable candidates = containing (text.Substring(start, MinMatch)) all

        if candidates.Length = 0 then
            start <- start + 1
        else
            // 一致する投稿がある限り、断片を伸ばす
            let mutable length = MinMatch
            let mutable growing = true

            while growing && start + length < text.Length do
                let longer = containing (text.Substring(start, length + 1)) candidates

                if longer.Length = 0 then
                    growing <- false
                else
                    candidates <- longer
                    length <- length + 1

            add candidates[rng.Next candidates.Length]
            start <- start + length

    // MinMatch より短い投稿は、丸ごと含まれていれば数える(そうしないと全部は集まらない)
    for i in 0 .. posts.Length - 1 do
        if posts[i].Length < MinMatch && text.Contains posts[i] then
            add i

    List.ofSeq found
