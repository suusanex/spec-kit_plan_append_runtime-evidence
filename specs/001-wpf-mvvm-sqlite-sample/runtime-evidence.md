# Runtime Evidence: WPF+MVVM Toolkit SQLite 最小サンプルアプリ

## Granularity

- 対象粒度: Container + Component
- 非対象粒度: Class / Method

## C4 Vocabulary

| ID | 種別 | 正式名 | 役割（1行） | 住所（実装の場所） | 主要IF/依存 |
|---|---|---|---|---|---|
| U-MainWindow | UI | Main Window | 入力フォーム・一覧表示・操作トリガ | WpfSqliteSample/Views/MainWindow.xaml | Binding, ICommand |
| C-MainViewModel | Component | Main ViewModel | 画面状態管理、入力検証、コマンド実行 | WpfSqliteSample/ViewModels/MainViewModel.cs | CommunityToolkit.Mvvm |
| R-ItemRepository | Component | Item Repository | Itemの永続化（取得・追加・削除） | WpfSqliteSample/Repositories/SqliteItemRepository.cs | Dapper, Microsoft.Data.Sqlite |
| D-SqliteFile | Data | SQLite File DB | Itemレコードの保存 | %APPDATA%/WpfSqliteSample/data.db | SQLite |

## Scenario Sections

### Scenario S-010: データ新規登録（成功パス）

#### Sequence (PlantUML)

```plantuml
@startuml
title S-010 データ新規登録（成功パス）

actor "User" as User
participant "U-MainWindow\nMain Window" as U_MainWindow
participant "C-MainViewModel\nMain ViewModel" as C_MainViewModel
participant "R-ItemRepository\nItem Repository" as R_ItemRepository
database "D-SqliteFile\nSQLite DB" as D_SqliteFile

autonumber

User -> U_MainWindow : [E1] タイトル/メモを入力して登録ボタン押下
U_MainWindow -> C_MainViewModel : [E2] AddItemCommand.Execute()
C_MainViewModel -> C_MainViewModel : [E3] ValidateAllProperties()
C_MainViewModel -> R_ItemRepository : [E4] AddAsync(item)
R_ItemRepository -> D_SqliteFile : [E5] INSERT INTO Items(...)
D_SqliteFile --> R_ItemRepository : [E6] 生成IDを返却
R_ItemRepository --> C_MainViewModel : [E7] 保存済みItemを返却
C_MainViewModel --> U_MainWindow : [E8] Items更新 + 入力フォームクリア
U_MainWindow --> User : [E9] 一覧へ新規行を表示

@enduml
```

#### Component–Step Map

| Component ID | 関与Step |
|---|---|
| U-MainWindow | E1, E2, E8, E9 |
| C-MainViewModel | E2, E3, E4, E7, E8 |
| R-ItemRepository | E4, E5, E6, E7 |
| D-SqliteFile | E5, E6 |

### Scenario S-011: データ新規登録（必須入力エラー）

#### Sequence (PlantUML)

```plantuml
@startuml
title S-011 データ新規登録（必須入力エラー）

actor "User" as User
participant "U-MainWindow\nMain Window" as U_MainWindow
participant "C-MainViewModel\nMain ViewModel" as C_MainViewModel

autonumber

User -> U_MainWindow : [E1] タイトル未入力で登録ボタン押下
U_MainWindow -> C_MainViewModel : [E2] AddItemCommand.Execute()
C_MainViewModel -> C_MainViewModel : [E3] ValidateAllProperties()

alt [E3] バリデーション失敗
  C_MainViewModel --> U_MainWindow : [E4] ErrorMessage設定 + 保存中止
  U_MainWindow --> User : [E5] 入力エラー表示
else [E3] バリデーション成功
  C_MainViewModel --> U_MainWindow : [E6] 継続処理へ
end

@enduml
```

#### Component–Step Map

| Component ID | 関与Step |
|---|---|
| U-MainWindow | E1, E2, E4, E5 |
| C-MainViewModel | E2, E3, E4, E6 |

### Scenario S-020: 起動時の一覧読み込み（DB自動初期化含む）

#### Sequence (PlantUML)

```plantuml
@startuml
title S-020 起動時の一覧読み込み（DB自動初期化含む）

actor "User" as User
participant "U-MainWindow\nMain Window" as U_MainWindow
participant "C-MainViewModel\nMain ViewModel" as C_MainViewModel
participant "R-ItemRepository\nItem Repository" as R_ItemRepository
database "D-SqliteFile\nSQLite DB" as D_SqliteFile

autonumber

User -> U_MainWindow : [E1] アプリ起動
U_MainWindow -> C_MainViewModel : [E2] 初期化処理開始
C_MainViewModel -> R_ItemRepository : [E3] 初期化 + GetAllAsync()
R_ItemRepository -> D_SqliteFile : [E4] DBファイル存在確認/作成
R_ItemRepository -> D_SqliteFile : [E5] CREATE TABLE IF NOT EXISTS Items
R_ItemRepository -> D_SqliteFile : [E6] SELECT * FROM Items ORDER BY CreatedAt DESC
D_SqliteFile --> R_ItemRepository : [E7] レコード一覧
R_ItemRepository --> C_MainViewModel : [E8] Item一覧返却
C_MainViewModel --> U_MainWindow : [E9] Itemsへ反映
U_MainWindow --> User : [E10] 一覧表示完了

@enduml
```

#### Component–Step Map

| Component ID | 関与Step |
|---|---|
| U-MainWindow | E1, E2, E9, E10 |
| C-MainViewModel | E2, E3, E8, E9 |
| R-ItemRepository | E3, E4, E5, E6, E7, E8 |
| D-SqliteFile | E4, E5, E6, E7 |

### Scenario S-030: 選択アイテム削除

#### Sequence (PlantUML)

```plantuml
@startuml
title S-030 選択アイテム削除

actor "User" as User
participant "U-MainWindow\nMain Window" as U_MainWindow
participant "C-MainViewModel\nMain ViewModel" as C_MainViewModel
participant "R-ItemRepository\nItem Repository" as R_ItemRepository
database "D-SqliteFile\nSQLite DB" as D_SqliteFile

autonumber

User -> U_MainWindow : [E1] 一覧で1件選択して削除ボタン押下
U_MainWindow -> C_MainViewModel : [E2] DeleteItemCommand.Execute()

alt [E2] SelectedItem が null
  C_MainViewModel --> U_MainWindow : [E3] 実行しない（ボタン無効状態維持）
  U_MainWindow --> User : [E4] 画面状態変更なし
else [E2] SelectedItem あり
  C_MainViewModel -> R_ItemRepository : [E5] DeleteAsync(selectedId)
  R_ItemRepository -> D_SqliteFile : [E6] DELETE FROM Items WHERE Id = ?
  D_SqliteFile --> R_ItemRepository : [E7] 実行結果
  R_ItemRepository --> C_MainViewModel : [E8] 削除完了
  C_MainViewModel --> U_MainWindow : [E9] Itemsから対象を除去
  U_MainWindow --> User : [E10] 一覧から消える
end

@enduml
```

#### Component–Step Map

| Component ID | 関与Step |
|---|---|
| U-MainWindow | E1, E2, E3, E4, E9, E10 |
| C-MainViewModel | E2, E3, E5, E8, E9 |
| R-ItemRepository | E5, E6, E7, E8 |
| D-SqliteFile | E6, E7 |

### Scenario S-040: DBアクセス失敗時のエラーハンドリング

#### Sequence (PlantUML)

```plantuml
@startuml
title S-040 DBアクセス失敗時のエラーハンドリング

actor "User" as User
participant "U-MainWindow\nMain Window" as U_MainWindow
participant "C-MainViewModel\nMain ViewModel" as C_MainViewModel
participant "R-ItemRepository\nItem Repository" as R_ItemRepository
database "D-SqliteFile\nSQLite DB" as D_SqliteFile

autonumber

User -> U_MainWindow : [E1] 登録または削除操作
U_MainWindow -> C_MainViewModel : [E2] AddItemCommand / DeleteItemCommand
C_MainViewModel -> R_ItemRepository : [E3] AddAsync / DeleteAsync
R_ItemRepository -> D_SqliteFile : [E4] SQL実行

alt [E4] DBロック/IO例外
  D_SqliteFile --> R_ItemRepository : [E5] 例外返却
  R_ItemRepository --> C_MainViewModel : [E6] 例外伝播
  C_MainViewModel -> C_MainViewModel : [E7] ErrorMessage設定 + IsBusy解除
  C_MainViewModel --> U_MainWindow : [E8] エラー表示用状態を通知
  U_MainWindow --> User : [E9] エラーメッセージ表示（再試行可能）
else [E4] 正常終了
  D_SqliteFile --> R_ItemRepository : [E10] 実行結果
  R_ItemRepository --> C_MainViewModel : [E11] 正常応答
end

@enduml
```

#### Component–Step Map

| Component ID | 関与Step |
|---|---|
| U-MainWindow | E1, E2, E8, E9 |
| C-MainViewModel | E2, E3, E7, E8 |
| R-ItemRepository | E3, E4, E5, E6, E10, E11 |
| D-SqliteFile | E4, E5, E10 |

## Scenario Ledger

| Scenario ID | シナリオ | 目的/価値 | Given | When | Then | 参加者（Vocabulary ID） | 入出力/メッセージ | 例外・タイムアウト・リトライ | 観測点（ログ/メトリクス） | 参照 |
|---|---|---|---|---|---|---|---|---|---|---|
| S-010 | [データ新規登録（成功パス）](#scenario-s-010-データ新規登録成功パス) | 入力内容を永続化し一覧へ反映 | アプリ起動済み | ユーザーが登録操作 | 新規Itemが保存されフォームがクリアされる | U-MainWindow, C-MainViewModel, R-ItemRepository, D-SqliteFile | AddItemCommand, INSERT, Items更新 | 失敗系はS-011/S-040で定義 | item_add_ok, items_count | FR-001, FR-002, FR-003, FR-008, SC-001 |
| S-011 | [データ新規登録（必須入力エラー）](#scenario-s-011-データ新規登録必須入力エラー) | 不正入力時の保存防止 | タイトル未入力 | 登録操作 | 保存されずエラー表示 | U-MainWindow, C-MainViewModel | ValidateAllProperties, ErrorMessage | バリデーションエラー時はDB未アクセス | validation_error_count | FR-007, SC-004 |
| S-020 | [起動時の一覧読み込み（DB自動初期化含む）](#scenario-s-020-起動時の一覧読み込みdb自動初期化含む) | 永続化データの再表示と初期化 | アプリ起動前 | アプリ起動 | DB初期化後に一覧表示 | U-MainWindow, C-MainViewModel, R-ItemRepository, D-SqliteFile | GetAllAsync, CREATE TABLE IF NOT EXISTS, SELECT | DB未存在は自動作成で吸収 | app_startup_ms, item_load_count | FR-003, FR-004, FR-009, SC-002, SC-005 |
| S-030 | [選択アイテム削除](#scenario-s-030-選択アイテム削除) | 不要データを削除し一覧反映 | 一覧にデータあり（または未選択） | 削除操作 | 対象削除または実行抑止 | U-MainWindow, C-MainViewModel, R-ItemRepository, D-SqliteFile | DeleteItemCommand, DELETE, Items除去 | 未選択は実行しない | item_delete_ok, item_delete_blocked | FR-005, FR-006, SC-005 |
| S-040 | [DBアクセス失敗時のエラーハンドリング](#scenario-s-040-dbアクセス失敗時のエラーハンドリング) | 障害時もUI操作継続可能にする | DB一時障害 | 登録/削除時にSQL実行 | エラー表示して再試行可能 | U-MainWindow, C-MainViewModel, R-ItemRepository, D-SqliteFile | 例外伝播, ErrorMessage, IsBusy解除 | リトライはユーザー再試行（自動再試行なし） | item_op_error_count | Edge Cases, SC-004 |
