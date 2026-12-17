# CRC3D3.ShaderServant

COM3D2 の `.mate` の情報から、外部シェーダーを使ったマテリアルを作る BepInEx プラグインです。ModItemExplorer は、オブジェクトを生成するときにこのプラグインを呼びます。

## 導入

1. ゲームを終了します。
2. `CRC3D3.ShaderServant.dll` を `BepInEx\plugins` 配下に置きます。
3. ゲーム本体と同じ場所に `ShaderServantPacks` フォルダーを作ります。
4. シェーダーと既定のマテリアルを含む AssetBundle をその直下に置きます。NPR 用のパック名は `nprshaders` です。
5. ゲームを起動し、`ShaderServantPacks\ShaderReport.txt` で読み込んだシェーダー名とマテリアル名を確認します。
6. ModItemExplorer から対象のアイテムを生成します。パックを追加したらゲームを再起動します。

## マテリアルの選択

- `foo_NPRMAT_NPRToon_.mate` には `com3d2mod_NPRToon_` を使います。最後の `_NPRMAT_` 以降が検索対象です。
- 一致しない場合は既定マテリアル名、シェーダー名の順にパック内を検索します。どちらも見つからない場合は ModItemExplorer 標準の変換を使います。
- `_SSKEYWORD` で終わる float は、末尾を除いた名前を大文字にしてキーワードに使います。値が 1 のときに有効になります。NPR の `Toggle` を含む float には `_ON` を付けます。
- キューブマップ用のプロパティには `cube` と `tex2d` のどちらも使えます。横一列、縦一列、十字、正距円筒図法、球面マップに対応します。

CRC3D3 の URP で旧シェーダーを表示するため、対象オブジェクトの `ForwardBase` パスを追加描画します。`ForwardAdd` の追加光源や COM3D2 固有のキャラクター用ステンシル処理は対象外です。

## 他のプラグインから呼ぶ

他のプラグインはこのプラグインを参照せず、GUID `CRC3D3.ShaderServant` のプラグインのインスタンスに対して、次の公開メソッドをリフレクションで呼びます。名前と引数を変えると呼び出し側が動かなくなります。

| メソッド | 内容 |
|---|---|
| `Material CreateMaterial(string sourceFileName, string mateName, string defMaterialName, string shaderName, IEnumerable<KeyValuePair<string, float>> floats, Renderer renderer, int subMesh)` | `.mate` のファイル名、マテリアル名、既定マテリアル名、シェーダー名、Float プロパティの名前と値から新しいマテリアルを作ります。`renderer` の `subMesh` 番目に旧シェーダーのパスを追加描画します。パックに対応するマテリアルがない場合は null を返します |
| `Cubemap CreateCubemap(Texture2D texture)` | キューブマップ用のプロパティに渡すテクスチャを `Cubemap` に変換します |

## ビルドと配備

ゲームを終了してからビルドします。ビルドだけ行う場合は `-p:Deploy=true` を省きます。

```powershell
dotnet build .\NPLShading -c Release -p:GameDir="D:\CRC 3D 3" -p:Deploy=true
```

## ライセンス

GPL-3.0 です。全文は [LICENSE.txt](LICENSE.txt) にあります。

このプラグインは、krypto5863 氏の [COM3D2.ShaderServant](https://github.com/krypto5863/COM3D2.ShaderServant) を kidonaru が改変したものです。2026 年 12 月に CRC 3D 3 向けに移植し、ModItemExplorer で使うようにしました。変更内容は Git の履歴で確認できます。
