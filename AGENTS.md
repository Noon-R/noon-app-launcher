# Noon Launcher

- 独立した Windows 向けアプリ。C# 5 / .NET Framework 4.8 WPF。外部パッケージ、通信、アプリの自動収集、常駐は不要。
- outputs/src の C# と埋め込み XAML が正本。outputs/build.ps1 -Test で単体 EXE を再構築し、work の隔離した架空データで検証する。
- 実行時の登録は outputs/data/library.json。実データを探索、テスト、コミットしない。デモを起動対象に含めない。
- 起動は保存済み ID から毎回検証し、アプリは http(s) またはローカルの既存 exe に限定。開発先の URL は http(s) に限定し、開発フォルダは既存のローカルディレクトリだけをシェルに渡す。lnk は引数なしの直接の exe だけを許可。プロセス起動境界はテストで差し替える。
- 日本語 UI を維持。変更時は登録、再読込、編集、絞り込み、拒否条件と画面のレンダリングを検証する。

- 共有の入口は [agent.md](agent.md)。作業開始時に [引き継ぎ](docs/dev/HANDOFF.md) を確認し、終了時に現状を更新する。Claude と Codex 共通の運用は [開発メモの使い方](docs/dev/README.md) を参照。
