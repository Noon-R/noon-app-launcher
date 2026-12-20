# 2026-12-20 ランチャーの開発先登録

- 担当: るなっくす。Windows の Noon Launcher ローカル作業。
- ブランチ: main（作業時点ではローカルのみ）。
- セッション名: 「Noon Launcher に開発先登録と引き継ぎを追加」。セッション URL は未記録。

## 変更
- `outputs/src/Library.cs`: 既存レコードに任意の GitHub、GitLab、ローカルフォルダを追加。
- `outputs/src/Main.cs` と `View.xaml`: 入力欄・カードのボタン・検索を追加。小さいウィンドウでも保存ボタンはスクロールの外に表示。
- `outputs/build.ps1`: テスト付きビルドは候補 EXE を検証してから通常の EXE に反映。

## 確認
- 非表示起動と 71 項目が成功。旧データ形式は架空の fixture、外部起動は差し替えで検証。実登録なし。
- 次は実カードでの起動。進捗は [HANDOFF.md](../HANDOFF.md)、運用判断は [ADR-0001](../../architecture/adr-0001-repo-owned-handoffs.md) を参照。
