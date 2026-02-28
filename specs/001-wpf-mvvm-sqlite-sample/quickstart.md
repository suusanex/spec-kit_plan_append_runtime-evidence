# Quickstart: WPF+MVVM Toolkit SQLite 最小サンプルアプリ

**Generated**: 2026-02-28  
**Phase**: 1 — 設計

このドキュメントは、開発者がプロジェクトをゼロから立ち上げるための最短手順を示します。

---

## 前提条件

| 必要なもの | バージョン |
|------------|-----------|
| .NET SDK | 8.0 以上 |
| Visual Studio | 2022 17.8 以上（WPF ワークロード） または VS Code + C# Dev Kit |
| OS | Windows 10 / 11 |

---

## プロジェクト作成手順

### 1. WPF プロジェクトを作成

```powershell
dotnet new wpf -n WpfSqliteSample -f net8.0
cd WpfSqliteSample
```

### 2. 必要な NuGet パッケージを追加

```powershell
dotnet add package CommunityToolkit.Mvvm
dotnet add package Microsoft.Data.Sqlite
dotnet add package Dapper
dotnet add package Microsoft.Extensions.DependencyInjection
```

### 3. プロジェクト構造を作成

```powershell
New-Item -ItemType Directory -Path Models, Repositories, ViewModels, Views
```

最終的なフォルダー構成:

```text
WpfSqliteSample/
├── App.xaml(.cs)          # DI コンテナ構築 + 起動制御
├── Models/
│   └── Item.cs            # POCO エンティティ
├── Repositories/
│   ├── IItemRepository.cs # インターフェース
│   └── SqliteItemRepository.cs  # Dapper + SQLite 実装
├── ViewModels/
│   └── MainViewModel.cs   # ObservableValidator 派生 ViewModel
└── Views/
    └── MainWindow.xaml(.cs) # XAML UI
```

### 4. App.xaml の StartupUri を削除

`App.xaml` から `StartupUri="MainWindow.xaml"` を削除し、`App.xaml.cs` の `OnStartup` でウィンドウを起動します。これにより DI コンテナ経由でウィンドウを生成できます。

### 5. ビルドと実行

```powershell
dotnet build
dotnet run
```

初回起動時、`%APPDATA%\WpfSqliteSample\data.db` が自動作成されます。

---

## アーキテクチャ概要

```
View (XAML)
  │  DataBinding (INotifyPropertyChanged)
  ▼
MainViewModel (CommunityToolkit.Mvvm ObservableValidator)
  │  インターフェース経由（IItemRepository）
  ▼
SqliteItemRepository (Dapper + Microsoft.Data.Sqlite)
  │
  ▼
SQLite DB (%APPDATA%\WpfSqliteSample\data.db)
```

| 層 | 責務 | 主要技術 |
|----|------|---------|
| View | 画面表示のみ。ロジック不含 | WPF XAML, DataBinding |
| ViewModel | 操作イベント処理・状態管理・入力検証 | CommunityToolkit.Mvvm |
| Repository | データ永続化（CRUD） | Dapper, Microsoft.Data.Sqlite |

---

## 主要フロー: データ登録

```
1. ユーザーが TextBox にタイトル入力
   → InputTitle プロパティ更新（PropertyChanged）
   → AddItemCommand.CanExecute が再評価

2. ユーザーが「登録」ボタンをクリック
   → AddItemCommand.Execute 呼び出し

3. MainViewModel.AddItemAsync()
   → ValidateAllProperties() でバリデーション
   → エラーあり → ErrorMessage を設定して終了
   → エラーなし → IsBusy = true
   → _repository.AddAsync(new Item { Title=..., Memo=..., CreatedAt=UtcNow }) 呼び出し
   → Repository が INSERT 実行、採番後の Item を返す
   → Items.Add(savedItem)
   → InputTitle = null; InputMemo = null
   → IsBusy = false

4. ListView が Items の変更を検知して一覧を更新
```

---

## 開発時の確認手順

### アイテム登録の確認
1. アプリ起動
2. 「タイトル」に任意のテキストを入力
3. 「登録」ボタンをクリック
4. ListView に登録したアイテムが表示されることを確認
5. 入力フォームがクリアされることを確認

### 永続化の確認
1. アイテムを数件登録
2. アプリを終了
3. アプリを再起動
4. 登録したアイテムが一覧に表示されることを確認

### 削除の確認
1. ListView からアイテムを選択
2. 「削除」ボタンをクリック
3. アイテムが一覧から消えることを確認
4. アプリを再起動し、削除したアイテムが表示されないことを確認

### バリデーションの確認
1. タイトルを空のまま「登録」ボタンをクリック
2. タイトルの TextBox に赤枠エラー表示が出ることを確認
3. DB への登録がされないことを確認（一覧が空のまま）

---

## トラブルシューティング

| 問題 | 確認場所 |
|------|---------|
| `%APPDATA%\WpfSqliteSample\` フォルダーが作られない | `App.OnStartup` の `SqliteItemRepository` 初期化を確認 |
| 一覧にデータが出ない | `MainViewModel` コンストラクタで `LoadItemsAsync()` が呼ばれているか確認 |
| 削除ボタンが押せない | `SelectedItem` が null になっていないか、ListView の `SelectedItem` バインディングを確認 |

---

## Success Criteria 検証結果

| ID | 検証内容 | 結果 |
|----|----------|------|
| SC-001 | 入力→登録→一覧反映が3操作以内で完了 | ✅ タイトル入力 → 登録クリック → 一覧表示の 3 操作で完了 |
| SC-002 | 再起動後に登録データが復元される | ✅ アプリ再起動後に `%APPDATA%/WpfSqliteSample/data.db` から表示復元 |
| SC-003 | View / ViewModel / Repository の責務分離 | ✅ View はバインディング中心、ViewModel は状態/コマンド、Repository は SQL 実行に分離 |
| SC-004 | 入力検証エラー後に修正して再試行できる | ✅ 空タイトルでエラー表示後、タイトル入力で再登録成功（`MainViewModelTests` で確認） |
| SC-005 | DB未存在から登録→一覧→削除→再起動が成立 | ✅ 新規DB自動作成、CRUD 実行、再起動後も削除状態維持を `SqliteItemRepositoryTests` と手動フローで確認 |
