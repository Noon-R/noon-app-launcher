# Project Kit: プロジェクト文書と ADR を作る

Windows PowerShell 5.1 または PowerShell 7 で、Noon Launcher リポジトリのルートから実行する。アプリのインストール、外部パッケージ、ネット接続は不要。

```powershell
# 新規・既存どちらのプロジェクトにも、足りない雛形だけを作る
.\tools\ProjectKit.ps1 init -Path 'D:\Projects\SampleApp' -Name 'サンプルアプリ'

# ADR を採番し、日付とタイトルを埋めた Proposed を作る
.\tools\ProjectKit.ps1 adr -Path 'D:\Projects\SampleApp' -Title '静的配信方式を選ぶ' -Slug static-hosting

# 生成物を確認するだけ
.\tools\ProjectKit.ps1 init -Path 'D:\Projects\SampleApp' -WhatIf
```

- `agent.md` が共通入口。Codex 用の `AGENTS.md` と Claude 用の `CLAUDE.md` は同じ入口を案内する。別のハーネスでは `agent.md` を明示して渡せる。どのハーネスでも自動読込されるわけではない。
- `docs/dev/PROJECT.md` の目的・対象、起動・検証方法を埋める。`HANDOFF.md` は現在地、`sessions/` は必要な作業回だけ、`docs/architecture/` は設計判断を記録する。
- 既存のファイルは上書きも追記もしない。既存の `AGENTS.md` や `CLAUDE.md` から共通入口への案内が必要なら、既存ルールを残したまま手動で `agent.md` へのリンクを追加する。Git の初期化、コミット、プッシュは行わない。
- ADR は対象フォルダにある最大番号の次を使う。ローカルの `docs/architecture/_template.md` があれば優先する。並行ブランチで ADR を作った場合は、統合時に番号の重複を確認する。
- 生成先にこのリポジトリの実例・利用者データは含まれない。雛形を別の場所から生成するときは、Noon Launcher をルートとするこのリポジトリから実行するか、`ProjectKit.ps1` をフルパスで呼び出す。

検証: `.\tools\Test-ProjectKit.ps1`。新規作成、再実行、既存ルールの保持、採番、プレビュー、エラーが出る入力を確認する。
