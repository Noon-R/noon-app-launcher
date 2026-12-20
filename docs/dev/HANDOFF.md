# 現在の引き継ぎ

更新日: 2026-12-20
対象: Noon Launcher（Windows）。非公開の GitHub Noon-R/noon-app-launcher の main に同期。アプリ機能と Project Kit は 04087df に含まれる。

## できたこと
- 既存の Web URL／Windows の EXE・引数なし LNK に加え、カードごとに GitHub、GitLab、開発フォルダを登録できる。起動先なしの開発専用カードも作れる。
- 既存登録のデータ形式は読み込み互換を維持。実データには触れていない。開発メモの正本は [ADR-0001](../architecture/adr-0001-repo-owned-handoffs.md) のとおりリポジトリ内に置く。

- [Project Kit](../../tools/README.md) で新規・既存プロジェクトに共通 agent.md、用途別の入口、引き継ぎと ADR の文書を作れる。既存文書を上書きしない。

## 確認済み／未確認
- 確認済み: `outputs\build.ps1 -Test`。Windows での非表示起動と 71 項目（旧形式・保存・再読込・カード・検索・拒否条件を含む）。
- 確認済み: Project Kit の40項目を Windows PowerShell 5.1 / PowerShell 7 で検証。新規、既存のルール保持、ADRの採番とプレビューを含む。
- 未確認: 実際の利用者の登録での既定ブラウザ／エクスプローラー起動。テストはシェルへの引き渡しを差し替え、架空の登録で確認した。

## 次の一手
- 実運用を試すときは、まず 1 件の既存カードにリポジトリと開発フォルダを追記し、カードから開く。
- Claude ⇄ Codex で引き継ぐときは、このファイルを渡す。作業の詳細は [2026-12-20 ランチャーの開発先登録](sessions/2026-12-20-launcher-development-targets.md)。
