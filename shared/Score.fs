/// レア度と汚さの採点
module Score

open System.Text.RegularExpressions

let private count (pattern: string) (text: string) = Regex.Matches(text, pattern).Count

/// 意外さに足す特徴ボーナス
let bonus (text: string) =
    (if count "[！？!?]{4,}|っっ" text > 0 then 0.3 else 0.0)
    + (if count "「[^」]+」" text > 0 then 0.2 else 0.0)
    + (if text.Length <= 12 then 0.3 else 0.0)

/// 下から 60% が N、88% までが R、98% までが SR、残りが SSR
let rarity (sortedSamples: float[]) (score: float) =
    let threshold ratio =
        sortedSamples[int (float (sortedSamples.Length - 1) * ratio)]

    if score > threshold 0.98 then "SSR"
    elif score > threshold 0.88 then "SR"
    elif score > threshold 0.60 then "R"
    else "N"

// 言葉の汚さ。posts.txt に実際に出てくる語を中心に選んでいる
let private dirtyWords =
    "死|クソ|くそ|やべ|やば|ヤバ|えっち|エッチ|バカ|アホ|殺|地獄|キモ|全裸|うんこ|ちんち|おっぱい|チ〇|シコ|性癖|カス(?!タ)|ハゲ"

/// 汚さの点数 = 言葉 + 叫び + 文の壊れ具合
let dirt (text: string) =
    let words = 2 * count dirtyWords text
    let shouts = count "[！？!?]{3,}|っ{2,}|ッ[！!]{2,}" text
    let unmatched = abs (count "「" text - count "」" text) + abs (count "[(（]" text - count "[)）]" text)
    let sprawl = if count "\n" text >= 4 then 1 else 0
    words + shouts + unmatched + sprawl

/// 汚さの段階: 0 清潔、1 うす汚れ、2 激汚
let dirtLevel points =
    if points = 0 then 0
    elif points <= 3 then 1
    else 2
