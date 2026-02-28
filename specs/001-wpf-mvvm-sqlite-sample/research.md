# Research: WPF+MVVM Toolkit SQLite 最小サンプルアプリ

**Generated**: 2026-02-28  
**Phase**: 0 — 設計前調査  
**Status**: Complete（NEEDS CLARIFICATION なし）

---

## RD-001: SQLite アクセスライブラリの選定

**Decision**: `Dapper` + `Microsoft.Data.Sqlite`

**Rationale**:
- Raw ADO.NET のみでは DataReader のマッピングが冗長になり、サンプルとしての読みやすさが下がる
- EF Core は DbContext ライフタイム管理・変更追跡・マイグレーションファイルという本質と無関係な複雑さを持ち込む
- Dapper は ADO.NET の薄いラッパーで SQL が明示的なまま、DataReader マッピングだけを省略できる
- リポジトリパターンとの相性が良く、SQL の教育的価値も保てる

**Alternatives considered**:
- Raw ADO.NET + Microsoft.Data.Sqlite: 書けるが冗長。採用しない
- EF Core SQLite Provider: オーバースペック。マイグレーション管理が不要な複雑さを導入する

**NuGet packages**:
- `Microsoft.Data.Sqlite`
- `Dapper`

---

## RD-002: DI（依存性注入）パターン

**Decision**: `Microsoft.Extensions.DependencyInjection` を `App.xaml.cs` 内で構築し、`IServiceProvider` を保持する

**Rationale**:
- .NET 8 + WPF でのデファクトスタンダード
- `StartupUri` を削除し `OnStartup` で `ServiceProvider.GetRequiredService<MainWindow>()` から起動
- コンストラクタインジェクションにより ViewModel への依存が明示的になる

**ライフタイム指針**:
- `IItemRepository` → `Singleton`（DB 接続文字列を保持するため）
- `MainViewModel` → `Transient`
- `MainWindow` → `Transient`

**Alternatives considered**:
- ViewModelLocator（MVVM Light 由来）: 現在は非推奨。採用しない
- コードビハインドで直接 `new ViewModel(new Repository(...))` と手書き: 小規模では可能だが DI の利点（テスト置き換え）を失う

---

## RD-003: MVVM プロジェクト構造

**Decision**: 以下の標準 4 層構成を採用

```text
WpfSqliteSample/
├── Models/          # POCO エンティティ（DB レコードと 1:1）
├── Repositories/    # IItemRepository インターフェース + SqliteItemRepository 実装
├── ViewModels/      # ObservableValidator 派生 ViewModel
├── Views/           # XAML + 最小限のコードビハインド（DataContext 注入のみ）
└── App.xaml.cs      # DI コンテナ構築 + 起動
```

**Rationale**:
- Models/: POCO。ViewModel に混入させない
- Repositories/: Services/ と区別して DB アクセスの意図を明確化
- ViewModels/: ObservableValidator を基底に InputValidation を組み込む
- Views/: ViewModel はコンストラクタインジェクションで受け取り DataContext に代入。ロジックなし

**Alternatives considered**:
- Services/ 1 層にまとめる: DB アクセスと UI サービスが混在してサンプルの意図が不明瞭になる

---

## RD-004: 入力バリデーション

**Decision**: `CommunityToolkit.Mvvm` の `ObservableValidator` + `[ObservableProperty]` + `[NotifyDataErrorInfo]` + `[Required]`

**Rationale**:
- `ObservableValidator` は `INotifyDataErrorInfo` を実装しており、WPF の `ValidatesOnNotifyDataErrors=True`（デフォルト）と自動連携する
- `[NotifyDataErrorInfo]` + Data Annotations 属性でプロパティ変更時に自動検証が走る
- `ValidateAllProperties()` を登録コマンド内で呼ぶことで未入力のまま Submit した場合もエラー表示できる

**XAML 側の設定**: `TextBox.Text` バインディングに `UpdateSourceTrigger=PropertyChanged` を指定することでリアルタイム検証が機能する

**Alternatives considered**:
- `IDataErrorInfo`: レガシー。`INotifyDataErrorInfo` の方がより詳細なエラー情報を扱える
- カスタム検証ロジックを ViewModel に手書き: CommunityToolkit.Mvvm の仕組みを活用しない選択。採用しない

---

## RD-005: DB ファイルパス

**Decision**: `%APPDATA%\WpfSqliteSample\data.db`（`Environment.SpecialFolder.ApplicationData`）

**Rationale**:
- exe と同じディレクトリは `Program Files` インストール時に書き込み権限なし
- `%APPDATA%` はユーザー書き込み常に可能。アプリ更新後もデータ保持。Windows 標準
- `Directory.CreateDirectory(appFolder)` はディレクトリ既存でも例外を出さないため起動時に毎回呼んで安全

**Alternatives considered**:
- exe 同ディレクトリ: 開発ローカルでは便利だが本番不適切。採用しない

---

## RD-006: DB 初期化タイミング

**Decision**: `App.OnStartup` で DI コンテナ構築時に `IItemRepository` ファクトリ内で `CREATE TABLE IF NOT EXISTS` を実行

**Rationale**:
- DB ファイルは SQLite の `SqliteConnection.Open()` で自動生成される
- `CREATE TABLE IF NOT EXISTS` は冪等なので毎回起動時に実行して安全
- リポジトリのコンストラクタ（または `InitializeAsync` メソッド）で初期化すると、依存が明示的になりテストでも再現可能

---

## RD-007: 非同期処理パターン

**Decision**: ViewModel コマンドハンドラーでは `ConfigureAwait` 省略、Repository 内 DB 操作では `ConfigureAwait(false)`

**Rationale**:
- ViewModel のコマンド（`[RelayCommand]` async Task）では await 後に `ObservableCollection.Add()` や `[ObservableProperty]` 更新が続くため、WPF の SynchronizationContext を保持する必要がある
- Repository の DB 操作は UI コンテキスト不要なので `ConfigureAwait(false)` でスレッドプール継続にする

---

## Summary: 確定技術スタック

| 項目 | 選定 |
|------|------|
| フレームワーク | WPF on .NET 8 |
| MVVM ライブラリ | CommunityToolkit.Mvvm 8.x |
| DB アクセス | Dapper + Microsoft.Data.Sqlite |
| DI | Microsoft.Extensions.DependencyInjection |
| バリデーション | ObservableValidator + Data Annotations |
| DB ファイル | `%APPDATA%\WpfSqliteSample\data.db` |
| 非同期 | async/await（Repository: ConfigureAwait(false)） |
