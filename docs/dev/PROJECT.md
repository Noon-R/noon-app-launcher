# Noon Launcher

## 目的
個人開発のアプリ・リポジトリ・開発フォルダを、Windows 上のカードから開く。作業の引き継ぎは各リポジトリに残し、ここでは入口だけ管理する。

## 起動・検証
- 起動: outputs/NoonLauncher.exe。
- アプリのビルドと検証: .\outputs\build.ps1 -Test。
- 開発文書の生成と ADR の検証: .\tools\Test-ProjectKit.ps1。
- 他のプロジェクトに使う: [Project Kit の使い方](../../tools/README.md)。

## 関連資料
- [開発の制約](../../AGENTS.md)
- [現在の引き継ぎ](HANDOFF.md)
- [開発メモの使い方](README.md)
- [ADR](../architecture/)
