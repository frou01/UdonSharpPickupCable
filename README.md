# UdonSharpPickupCable

VRChat ワールド向けの、手で抜き差しできる多芯ケーブルのライブラリです（UdonSharp）。

ケーブルをつなぐと、つながった機器どうしで値を共有できます。途中で分岐するケーブル、Pin の足りないソケット、クロス配線も扱えます。芯ごとにコンポーネントを作る必要はありません。

> アルファ版（0.0.1-alpha.1）です。名前や仕様は変わることがあります。

## 必要なもの

- Unity 2022.3
- VRChat Worlds SDK 3.7.4 以降（`com.vrchat.worlds`）
- `com.frou01.lupick` 7.2.0 以降（プラグとソケットの抜き差し）
- `com.frou01.utils` 9.1.0 以降

## 導入

[GitHub の Releases](https://github.com/frou01/UdonSharpPickupCable/releases) から `.unitypackage` または `.zip` をダウンロードして、プロジェクトに追加します。依存するパッケージは先に入れておいてください。

## 試してみる

`Samples/Scenes/` に動作確認用のシーンがあります。

| シーン | 内容 |
|---|---|
| `WireTest_SingleFloat` | 芯が1本（`float`）のケーブル |
| `WireTest_MultiWire` | 芯が4本（`float` / `float` / `int` / `UdonSharpBehaviour`）のケーブル |

機器側の書き方の例は `Samples/Scripts/` にあります。

## 用語

| 用語 | 意味 |
|---|---|
| Cable | Wire と Terminal を持つもの。ケーブル、車体内の配線、機器の接続部など |
| Wire | Cable の中の1本の芯。番号は Cable の中で共通 |
| Terminal | Cable の端（プラグやソケット）。Pin を持ち、相手の Terminal と1対1でつながる。1つの Cable に複数置ける |
| Pin | Terminal の中の接点。相手の**同じ番号**の Pin とつながる |
| Net | 電気的につながっている Wire の集まり |
| 疑似ポインタ | Net で共有する値の入れ物（`float[]` などの配列） |

## 基本の使い方

### 1. Cable と Terminal を置く

1. GameObject に `Cable` を付けます。ただの配線なら基底の `Cable` のままで使えます。機器につなぐ Cable は「機器をつなぐ」のように継承して作ります。
2. ケーブルの端ごとに `Terminal` を付けて、次の2つを設定します。
   - `cable`: この Terminal が属する Cable
   - `pinToWireMap`: Pin 番号ごとの Wire 番号（下記）

Cable の `terminals` は、シーンの処理時に自動で設定されるので、設定は要りません。

### 2. Pin と Wire を対応させる

`pinToWireMap` のインデックスが Pin 番号、値が Wire 番号です。その Pin がないときは `-1` にします。1つの Wire を複数の Pin に割り当ててもかまいません。

```
pinToWireMap = { 0, 1, -1, 2 }
// Pin 0 → Wire 0
// Pin 1 → Wire 1
// Pin 2 → なし
// Pin 3 → Wire 2
```

Pin は「相手と向かい合う位置の番号」で、物理的なピン番号とは違うことがあります。

- **Pin の数が相手と違うとき:** 相手にない番号の Pin は、つながっていないものとして扱います。
- **並びが反転するコネクタ:** 反転した割り当てにして吸収します。

### 3. 抜き差しできるようにする

LUPick の仕組みの上で動くコンポーネントを使います。LUPick 自体の設定は、LUPick の説明を見てください。

- プラグ: `PlugPickup` を付けて、`linkedTerminal` に Terminal を設定します。
- ソケット: `SocketCatchCollider` を付けて、`linkedTerminal` に Terminal を設定します。

ソケットにプラグが入ると Terminal がつながり、抜けると切れます。標準では、ソケットは空いていれば `PlugPickup` をどれでも受け入れます（受け入れ条件の変え方は「接続できるプラグを制限する」）。

スクリプトから直接つなぐこともできます。

```csharp
terminalA.Connect(terminalB); // すでにつながっていれば、先に切ってからつなぐ
terminalA._Disconnect();
```

**同期について:** このパッケージは接続状態も疑似ポインタの値も同期しません。ローカルで「つながった・切れた」を受けて、疑似ポインタを配り直すだけです。プレイヤー間で揃える処理は、別に用意してください。

## 機器をつなぐ

`Cable` を継承して、必要なメソッドをオーバーライドします。`float` を1つ受け渡す例です（`Samples/Scripts/SimpleFloatCable.cs` を短くしたもの）。

```csharp
public class MyCable : Cable
{
    public float defaultValue;

    // 今書いているか、書いている値。Net が変わったときに書き直すために覚えておく
    public bool isWriting;
    public float valueToWrite;

    [NonSerialized] public float[] pointer;

    void Start()
    {
        // 同じ Net の別の Cable が先に配り直していれば、やらなくてよい
        if (currentPointers != null && currentPointers.Length > 0 && currentPointers[0] != null) return;
        RequestRefresh(0);
    }

    // Wire ごとの配列を作る。Wire の数はこの長さで決まる
    protected override object[] CreateSourcePointers()
    {
        object[] sourcePointers = new object[1];
        sourcePointers[0] = new float[1];
        return sourcePointers;
    }

    // 要素だけを書き換える。配列を作り直さないこと
    protected override void ResetToDefault(int wire, Array pointer)
    {
        ((float[])pointer)[0] = defaultValue;
    }

    // 参照を差し替える。書いている Cable はここで書き直す
    protected override void OnNetChanged(int wire, Array pointer)
    {
        this.pointer = (float[])pointer;
        if (isWriting) this.pointer[0] = valueToWrite;
    }

    // 書き始める・値を変える
    public void Write(float value)
    {
        isWriting = true;
        valueToWrite = value;
        if (pointer != null) pointer[0] = value;
    }

    // 書くのをやめる。配り直して、Net の値をデフォルトか、ほかに書いている Cable の値に戻す
    public void StopWriting()
    {
        isWriting = false;
        RequestRefresh(0);
    }
}
```

値を読むときは、受け取った `pointer` を直接読みます。クラスのメンバを辿らないので、毎フレーム読んでも負荷が小さく済みます。

書くか読むかの区別はありません。配列を持つ Cable は、どれも同じ配列に書くことも読むこともできます。誰がいつ書くかは、継承先で決めます。

### Net が変わったときの流れ

1. Net の中を探索して、配列を持つ Wire を集めます。
2. 最初に見つけた配列を Net の疑似ポインタにして、その持ち主の `ResetToDefault` で値をデフォルトに戻します。
3. 配列を持つ Wire それぞれに `OnNetChanged` を呼びます。
4. 配列を持つ Wire それぞれに `PostNetChanged` を呼びます。

`OnNetChanged` は1つずつ順番に呼ばれるので、その時点ではほかの Cable がまだ書いていないことがあります。**書くのは `OnNetChanged`、読むのは `PostNetChanged` から**にすると、全員が書いたあとの値を読めます。

### オーバーライドできるメソッド

| メソッド | 呼ばれるとき・役割 |
|---|---|
| `CreateSourcePointers()` | 初めて必要になったときに1回。Wire ごとの配列を作る。機器がつながっていない Wire は `null` にする |
| `ResetToDefault(wire, pointer)` | Net が変わったときに1回。Net の疑似ポインタの持ち主だけが呼ばれる。`pointer` の要素をデフォルト値で上書きする |
| `OnNetChanged(wire, pointer)` | Net が変わったとき。参照を差し替え、書く Cable はここで書く |
| `PostNetChanged(wire)` | 全員の `OnNetChanged` が終わったあと。値を読む、接続を変える、などはここで |
| `WantsWrittenNotification(wire)` | 書き込みの通知を受けるかどうかを返す（下記） |
| `OnWritten(wire)` | 書き込みの通知を受けたとき（下記） |

どれも `protected` です。`protected override` でオーバーライドしてください。

### 気をつけること

- **通知のたびに参照を差し替える:** `OnNetChanged` で渡される `pointer` は、Net が変わると別の配列になることがあります。
- **配列を作り直さない:** 作り直すと、ほかの Cable が古い配列を見続けます。要素だけを書き換えます。
- **Net が変わるたびに値はデフォルトに戻る:** 書き続けたい Cable は、書いているかどうかと書いている値を覚えておき、`OnNetChanged` で毎回書き直してください（例の `isWriting` と `valueToWrite`）。書くのをやめてデフォルトに戻したいときは、`RequestRefresh(wire)` を呼びます。
- **複数の Cable が書くとき:** 最後に書いた値が残ります。どう扱うかは継承先で決めてください。
- **同じ Net の Wire は同じ型にする:** 型の違う配列が同じ Net に来ないように配線してください。
- **接続を変えるのは `PostNetChanged` の中で:** `OnNetChanged` の中で `Connect` / `_Disconnect` を呼ぶと、ほかの Cable への通知が終わる前に配り直しが始まります。
- **配列を作っていない Wire には通知が届かない:** `CreateSourcePointers` でその Wire の配列を作ってください。
- **別のインスタンスのメソッドを呼ぶとき（UdonSharp の制限）:** 継承先で override した public でないメソッドを別のインスタンスから呼ぶと、Udon 上では何も起きず、エラーも出ません（戻り値は false などの既定値）。上のフックは基底の Cable が中継を通して呼んでいるので、オーバーライドするだけなら気にしなくて大丈夫です。自分で同じような仕組みを作るときは、public にするか、override しないメソッドを中継にして、その中から this のメソッドを呼んでください。

### 書き込みの通知

毎フレーム読まなくても、ほかの Cable が書いたことを知る仕組みです。ランプやリレーのように、たまにしか変わらない値に向いています。毎フレーム変わる値は、Update で読むほうが軽く済みます。

```csharp
// 書いた側: 書いたあとに呼ぶ。配列に書くだけでは通知されない
pointer[0] = value;
NotifyWritten(0);

// 受け取る側: 希望した Wire にだけ届く
protected override bool WantsWrittenNotification(int wire) { return true; }

protected override void OnWritten(int wire)
{
    // pointer を読む
}
```

- 通知の相手は配り直しのときに決まります。`WantsWrittenNotification` の結果をあとから変えたら、`RequestRefresh(wire)` を呼んでください。
- `NotifyWritten` を呼んだ Wire 自身には届きません。同じ Cable の別の Wire が同じ Net にいれば、そちらには届きます。
- `NotifyWritten` は `PostNetChanged` 以降に呼んでください。`OnNetChanged` の中では、通知の相手がまだ前の Net のままです。
- 1回の `NotifyWritten` で、相手それぞれに `OnWritten` が1回ずつ呼ばれます。配線が輪になっていても、それだけでは繰り返しません。
- `OnWritten` の中で別の Wire に書いて `NotifyWritten` を呼ぶこともできます。その連鎖が元の Wire に戻ってくると止まらなくなるので、そうならないようにしてください。

## 配線の例

### クロス配線

ケーブルの両端の Terminal で、割り当てを変えます。

```
一方の端: pinToWireMap = { 0, 1, 2 }
もう一方: pinToWireMap = { 2, 1, 0 }
```

### 分岐（Y 字ケーブル）

1つの Cable に Terminal を3つ置き、それぞれに同じ Wire を割り当てます。

### スイッチ

同じ Cable の Terminal 2つを `Connect` / `_Disconnect` すると、Wire どうしをつないだり切ったりできます。

```csharp
a.pinToWireMap = new int[] { 0 }; // Wire 0 側
b.pinToWireMap = new int[] { 1 }; // Wire 1 側

a.Connect(b);   // スイッチを入れる: Wire 0 と Wire 1 が同じ Net になる
a._Disconnect(); // スイッチを切る
```

多極スイッチは Pin を増やします。切り替えスイッチは、共通側の Terminal 1つと接点側の Terminal 2つをつなぎ替えます。

### リレー

通知を受けて接点を動かすときは、`PostNetChanged` の中で `Connect` / `_Disconnect` を呼びます。リレーどうしがフィードバックすると止まらなくなることがあるので、配線で避けてください。

## 接続できるプラグを制限する

`SocketCatchCollider` の `validationPickup` と、`PlugPickup` の `GetPlugTypeName` をオーバーライドします。

```csharp
public class MyPlug : PlugPickup
{
    public override string GetPlugTypeName()
    {
        return "Jumper";
    }
}

public class MySocket : SocketCatchCollider
{
    public override bool validationPickup(LUPickUpRC_RootChangeable pickup)
    {
        if (!base.validationPickup(pickup)) return false;
        return pickup.GetComponent<PlugPickup>().GetPlugTypeName() == "Jumper";
    }
}
```

## デバッグ

Cable の `_DebugLogCurrentPointers()` を呼ぶと、Wire ごとの疑似ポインタの内容をログに出します。hash が同じ Wire は、同じ配列を共有しています。

つながるはずの Wire の値が揃わないときは、まず `pinToWireMap` が設定されているかを確認してください。

## 動作確認の状況

| 内容 | エディタのテスト | Udon 上 |
|---|---|---|
| 芯が1本のケーブル | 済み | 済み |
| 多芯（型の混在）、クロス配線、Pin の数が違う相手 | 済み | 済み |
| 分岐、スイッチ、リレー | 済み | 未確認 |
| 書き込みの通知 | 済み | 済み |
| 接続できるプラグの制限 | なし | 未確認 |

## 今後の予定

- 無性コネクタの表示（接触したコネクタどうしの中点へ移動する表示器）

## ライセンス

MIT License。詳しくは `LICENSE` を見てください。
