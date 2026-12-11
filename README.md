# GhqExplorer

エクスプローラーで Ctrl+G を押すと [ghq](https://github.com/x-motemen/ghq) のリポジトリ一覧を開き、選んだリポジトリへ移動する常駐ツールです。

Windows 11 で動きます。`ghq` に PATH が通っている必要があります。

## インストール・更新

PowerShell で実行します。管理者権限は不要です。

```powershell
irm https://github.com/rabitarochan/ghq-explorer/releases/latest/download/GhqExplorer.exe -OutFile $env:TEMP\GhqExplorer.exe
& $env:TEMP\GhqExplorer.exe /install
```

`%LOCALAPPDATA%\Programs\GhqExplorer` に入り、次回からログイン時に自動で起動します。

## アンインストール

```powershell
& $env:LOCALAPPDATA\Programs\GhqExplorer\GhqExplorer.exe /uninstall
```

## リリース

`v1.2.3` 形式のタグを push すると、GitHub Actions がビルドしてリリースを作成します。
