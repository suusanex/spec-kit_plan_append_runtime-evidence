# Tasks: WPF+MVVM Toolkit SQLite 最小サンプルアプリ

**Input**: Design documents from `/specs/001-wpf-mvvm-sqlite-sample/`  
**Prerequisites**: plan.md ✅ spec.md ✅ research.md ✅ data-model.md ✅ contracts/ ✅ quickstart.md ✅  
**Tests**: xUnit による ViewModel/Repository テストと Success Criteria 検証タスクを実施  
**Branch**: `001-wpf-mvvm-sqlite-sample`

## Format: `[ID] [P?] [Story?] Description`

- **[P]**: 他タスクと並列実行可能（異なるファイル、未完了タスクへの依存なし）
- **[US1/US2/US3]**: 対応するユーザーストーリー
- ファイルパスは各タスク本文に明記

---

## Phase 1: Setup（プロジェクト初期化）

**Purpose**: WPF プロジェクトの作成と依存パッケージの導入

- [ ] T001 `dotnet new wpf -n WpfSqliteSample -f net8.0-windows` でプロジェクトを作成し、ソリューションファイル（`WpfSqliteSample.sln`）を追加する
- [ ] T002 NuGet パッケージを 4 つ追加する（`CommunityToolkit.Mvvm`、`Microsoft.Data.Sqlite`、`Dapper`、`Microsoft.Extensions.DependencyInjection`）in `WpfSqliteSample/WpfSqliteSample.csproj`
- [ ] T003 [P] フォルダー構造を作成する（`WpfSqliteSample/Models/`、`WpfSqliteSample/Repositories/`、`WpfSqliteSample/ViewModels/`、`WpfSqliteSample/Views/`）

---

## Phase 2: Foundational（全ストーリー共通基盤）

**Purpose**: 全ユーザーストーリーが依存するエンティティ・インターフェース・DI 基盤の実装

**⚠️ CRITICAL**: このフェーズが完了するまで、いずれのユーザーストーリー実装も開始できない

- [ ] T004 `Item` POCO エンティティを実装する(`Id: int`, `Title: string`, `Memo: string?`, `CreatedAt: DateTime`) in `WpfSqliteSample/Models/Item.cs`
- [ ] T005 [P] `IItemRepository` インターフェースを定義する（`GetAllAsync`, `AddAsync(Item) → Task<Item>`, `DeleteAsync(int id)`） in `WpfSqliteSample/Repositories/IItemRepository.cs`
- [ ] T006 `SqliteItemRepository` のコンストラクタ・DB ファイルパス（`%APPDATA%/WpfSqliteSample/data.db`）・`Directory.CreateDirectory` + `CREATE TABLE IF NOT EXISTS Items` を実装し、`IItemRepository` を実装するスケルトンを作成する in `WpfSqliteSample/Repositories/SqliteItemRepository.cs`
- [ ] T007 `App.xaml` から `StartupUri` を削除し、`App.xaml.cs` に `Microsoft.Extensions.DependencyInjection` を使った DI コンテナを構築する（`IItemRepository → SqliteItemRepository` を `Singleton`、`MainViewModel` と `MainWindow` を `Transient` で登録）し、`OnStartup` で `GetRequiredService<MainWindow>().Show()` を呼ぶ in `WpfSqliteSample/App.xaml` と `WpfSqliteSample/App.xaml.cs`
- [ ] T008 `MainWindow.xaml.cs` のコンストラクタを `public MainWindow(MainViewModel vm)` に変更し、`DataContext = vm` のみを設定する in `WpfSqliteSample/Views/MainWindow.xaml.cs`

**Checkpoint**: Foundation 完了 — ユーザーストーリー実装を開始できる

---

## Phase 3: User Story 1 — データ新規登録（Priority: P1）🎯 MVP

**Goal**: フォームへの入力 → 登録ボタン → DB 保存 + 一覧反映 + フォームクリアの一連の流れを実現する

**Independent Test**: アプリを起動し、タイトルを入力して登録ボタンを押すと一覧にアイテムが表示され、フォームがクリアされる（同一セッション内に完結）

- [ ] T009 [US1] `MainViewModel` を `ObservableValidator` から派生させ、`[ObservableProperty][NotifyDataErrorInfo][Required]` の `InputTitle`、`[ObservableProperty]` の `InputMemo`・`ErrorMessage`・`IsBusy`、`ObservableCollection<Item> Items` を定義する in `WpfSqliteSample/ViewModels/MainViewModel.cs`
- [ ] T010 [US1] `SqliteItemRepository.AddAsync(Item item)` を Dapper の `ExecuteScalarAsync<int>` で INSERT し、採番後の Id を持つ Item を返す実装をする in `WpfSqliteSample/Repositories/SqliteItemRepository.cs`
- [ ] T011 [US1] `[RelayCommand(CanExecute = nameof(CanAddItem))]` を付けた `AddItemAsync()` を実装する（`ValidateAllProperties()` → エラー時 `ErrorMessage` セット・中止、成功時 `IsBusy=true` → `_repository.AddAsync` → `Items.Add` → フォームクリア → `IsBusy=false`）in `WpfSqliteSample/ViewModels/MainViewModel.cs`
- [ ] T012 [US1] `MainWindow.xaml` にフォーム領域（タイトル `TextBox` を `UpdateSourceTrigger=PropertyChanged, ValidatesOnNotifyDataErrors=True` でバインド、メモ `TextBox`、登録ボタン `Command="{Binding AddItemCommand}"`、`ErrorMessage` 表示用 TextBlock を配置）を実装する in `WpfSqliteSample/Views/MainWindow.xaml`
- [ ] T013 [US1] `MainWindow.xaml` に `ListView`（`ItemsSource="{Binding Items}"`）と列定義（Title・Memo・CreatedAt）を追加する in `WpfSqliteSample/Views/MainWindow.xaml`

**Checkpoint**: US1 が単独で動作確認可能 — タイトル入力 → 登録 → 一覧反映 → フォームクリア、タイトル未入力 → エラー表示

---

## Phase 4: User Story 2 — データ一覧表示・永続化確認（Priority: P2）

**Goal**: アプリ起動時に既存 DB データを自動ロードし、再起動後も登録データが表示されることを確認できる

**Independent Test**: データを登録してアプリを終了・再起動すると、登録したデータが一覧に表示される

- [ ] T014 [US2] `SqliteItemRepository.GetAllAsync()` を Dapper の `QueryAsync<Item>` で `SELECT * FROM Items ORDER BY CreatedAt DESC` として実装する in `WpfSqliteSample/Repositories/SqliteItemRepository.cs`
- [ ] T015 [US2] `MainViewModel` のコンストラクタで `LoadItemsAsync()` を非同期呼び出しし（`_ = LoadItemsAsync()`）、`GetAllAsync` の結果を `Items` に反映する。例外発生時は `ErrorMessage` にセットする in `WpfSqliteSample/ViewModels/MainViewModel.cs`

**Checkpoint**: US2 が単独で動作確認可能 — 登録後に再起動して一覧が復元される、初回起動でエラーなく空一覧が表示される

---

## Phase 5: User Story 3 — データ削除（Priority: P3）

**Goal**: 一覧でアイテムを選択して削除ボタンを押すと DB から削除され、一覧からも即時消える

**Independent Test**: 一覧からアイテムを選択し削除ボタンを押すと消え、再起動後も消えたまま

- [ ] T016 [US3] `SqliteItemRepository.DeleteAsync(int id)` を Dapper の `ExecuteAsync` で `DELETE FROM Items WHERE Id = @id` として実装する in `WpfSqliteSample/Repositories/SqliteItemRepository.cs`
- [ ] T017 [US3] `MainViewModel` に `[ObservableProperty][NotifyCanExecuteChangedFor(nameof(DeleteItemCommand))] SelectedItem` を追加し、`[RelayCommand(CanExecute = nameof(CanDeleteItem))]` を付けた `DeleteItemAsync()` を実装する（`DeleteAsync(SelectedItem.Id)` → `Items.Remove(SelectedItem)` → `SelectedItem = null`）in `WpfSqliteSample/ViewModels/MainViewModel.cs`
- [ ] T018 [US3] `MainWindow.xaml` の `ListView` に `SelectedItem="{Binding SelectedItem}"` バインディングを追加し、削除ボタン（`Command="{Binding DeleteItemCommand}"`）を追加する in `WpfSqliteSample/Views/MainWindow.xaml`

**Checkpoint**: US3 が単独で動作確認可能 — アイテム選択 → 削除 → 一覧から消える → 再起動後も消えたまま、未選択時は削除ボタン無効

---

## Phase 6: Polish（共通横断的改善）

**Purpose**: 複数ストーリーにまたがる仕上げと動作確認

- [ ] T019 [P] `BoolToVisibilityConverter` と `StringToVisibilityConverter` を実装し `App.xaml` に Static Resource として登録する in `WpfSqliteSample/Converters/BoolToVisibilityConverter.cs` および `WpfSqliteSample/App.xaml`
- [ ] T020 `MainWindow.xaml` に `IsBusy` 用 `ProgressBar`（`IsIndeterminate="{Binding IsBusy}"`）と、T012で配置した `ErrorMessage` TextBlock への Visibility 制御（`StringToVisibilityConverter` 使用）を適用する in `WpfSqliteSample/Views/MainWindow.xaml`
- [ ] T021 [P] `MainWindow.xaml` 先頭に `d:DataContext="{d:DesignInstance Type=vm:MainViewModel, IsDesignTimeCreatable=True}"` を追加してデザイン時プレビューを有効化する in `WpfSqliteSample/Views/MainWindow.xaml`
- [ ] T022 quickstart.md の「開発時の確認手順」を全て実施し、登録 → 一覧表示 → 削除 → 再起動永続化確認の E2E フローが問題なく完了することを確認する

---

## Phase 7: Validation & Runtime Evidence（検証・証跡）

**Purpose**: テスト方針の実行、Success Criteria の個別検証、runtime-evidence の更新

- [ ] T023 [P] `WpfSqliteSample.Tests`（xUnit）を作成し、`MainViewModel` のユニットテスト（必須入力、登録成功時クリア、未選択時削除不可、エラー後再試行）を追加する in `WpfSqliteSample.Tests/ViewModels/MainViewModelTests.cs`
- [ ] T024 [P] `SqliteItemRepository` のテスト（Add/GetAll/Delete、初期化処理）を追加する in `WpfSqliteSample.Tests/Repositories/SqliteItemRepositoryTests.cs`
- [ ] T025 SC-001 検証（入力→登録→一覧反映が3操作以内）を実施し結果を `quickstart.md` に追記する
- [ ] T026 SC-002 検証（再起動後の永続化）を実施し結果を `quickstart.md` に追記する
- [ ] T027 SC-003 検証（View/ViewModel/Repository の責務分離と依存方向）を実施し結果を `quickstart.md` に追記する
- [ ] T028 SC-004 検証（入力検証エラー後の再試行）を実施し結果を `quickstart.md` に追記する
- [ ] T029 SC-005 検証（DB未存在から登録→一覧→削除→再起動）を実施し結果を `quickstart.md` に追記する
- [ ] T030 `runtime-evidence.md` を更新し、S-010/S-011/S-020/S-030/S-040 の各「Sequence (PlantUML)」「Component–Step Map」「Scenario Ledger」整合を反映する

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup（Phase 1）**: 依存なし — 即座に開始可能
- **Foundational（Phase 2）**: Setup 完了後に開始 — **全ユーザーストーリーをブロック**
- **User Stories（Phase 3〜5）**: Foundational 完了後に開始。優先度順（US1 → US2 → US3）または並列実施可能
- **Polish（Phase 6）**: 全ユーザーストーリー完了後に開始
- **Validation & Runtime Evidence（Phase 7）**: Phase 6 完了後に開始

### User Story Dependencies

| Story | 前提 | 他ストーリーへの依存 |
|-------|------|------|
| US1（P1） | Phase 2 完了 | なし（単独 MVP） |
| US2（P2） | Phase 2 完了 | US1 のデータ登録で動作確認するが実装は独立 |
| US3（P3） | Phase 2 完了 | US1 の一覧表示を利用するが実装は独立 |

### ストーリー内の順序

各ストーリー内での実装順: Repository 層 → ViewModel 層 → View 層

### Parallel Opportunities

```
── Phase 1 ──────────────────────────────────────
  T001（プロジェクト作成）
    └─ T002（NuGet）
    └─ T003[P]（フォルダー作成）

── Phase 2 ──────────────────────────────────────
  T004（Item.cs）
    ├─ T005[P]（IItemRepository）
    └─ T006（SqliteItemRepository スケルトン）
         └─ T007（App.xaml.cs DI）
              └─ T008（MainWindow.xaml.cs）

── Phase 3 (US1) ─────────────────────────────────
  T009（MainViewModel 基盤）
  T010[P]（AddAsync 実装）— T009 と並列可
    └─ T011（AddItemCommand）※ T009 完了後
         └─ T012（MainWindow フォーム）
              └─ T013（ListView 追加）

── Phase 4 (US2) ─────────────────────────────────
  T014（GetAllAsync 実装）
    └─ T015（LoadItemsAsync）

── Phase 5 (US3) ─────────────────────────────────
  T016（DeleteAsync 実装）
    └─ T017（DeleteItemCommand）
         └─ T018（削除ボタン追加）

── Phase 6 ──────────────────────────────────────
  T019[P]（Converters）
  T021[P]（d:DataContext）— T019 と並列可
    └─ T020（IsBusy/Error 表示）※ T019 完了後
         └─ T022（E2E 確認）

── Phase 7 ──────────────────────────────────────
  T023[P]（ViewModel テスト）
  T024[P]（Repository テスト）
    └─ T025〜T029（SC個別検証）
         └─ T030（runtime-evidence 更新）
```

---

## Implementation Strategy

| フェーズ | 完了時のデモ可能な価値 |
|---------|----------------------|
| Phase 1+2 | ビルド通過・起動確認（一覧は空） |
| Phase 3（US1 MVP） | タイトル入力 → 登録 → 一覧反映（同セッション内） |
| Phase 4（US2追加） | 再起動後にデータが復元されることを確認 |
| Phase 5（US3追加） | アイテム選択 → 削除 → 永続的に消えることを確認 |
| Phase 6（Polish） | UIの仕上げとE2E実行準備が完了 |
| Phase 7（完成） | xUnit + SC-001〜SC-005検証 + runtime-evidence 更新が完了 |

**Suggested MVP scope**: Phase 1〜3（US1 完了）で MVVM + SQLite 書き込み連携の最小サンプルとして成立。

---

## Task Count Summary

| フェーズ | タスク数 |
|---------|--------|
| Phase 1: Setup | 3 |
| Phase 2: Foundational | 5 |
| Phase 3: US1 (P1) | 5 |
| Phase 4: US2 (P2) | 2 |
| Phase 5: US3 (P3) | 3 |
| Phase 6: Polish | 4 |
| Phase 7: Validation & Runtime Evidence | 8 |
| **合計** | **30** |
