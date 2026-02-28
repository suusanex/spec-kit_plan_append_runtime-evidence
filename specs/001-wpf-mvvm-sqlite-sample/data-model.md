# Data Model: WPF+MVVM Toolkit SQLite 最小サンプルアプリ

**Generated**: 2026-02-28  
**Phase**: 1 — 設計  
**Source**: spec.md § Key Entities, research.md § RD-001〜RD-003

---

## Entities

### Item（アイテム）

1 件の登録データを表すドメインエンティティ。

| フィールド | 型 | 制約 | 説明 |
|------------|-----|------|------|
| `Id` | `int` | PK, NOT NULL, AUTO INCREMENT | 一意識別子。DB 側で自動採番 |
| `Title` | `string` | NOT NULL, 長さ 1〜200 | アイテムのタイトル（必須） |
| `Memo` | `string?` | NULL 許容 | メモ（任意）。最大 1000 文字 |
| `CreatedAt` | `DateTime` | NOT NULL, DEFAULT = 登録時刻 | 登録日時。UTC で保存、表示時にローカル変換 |

**バリデーションルール**:
- `Title` は 1 文字以上、200 文字以内。空白のみ不可
- `Memo` は NULL または 1000 文字以内
- `CreatedAt` はアプリ側で `DateTime.UtcNow` を付与（ユーザー入力なし）

**状態遷移**:
```
(未登録) → [Add操作] → Persisted（登録済み）→ [Delete操作] → (削除済み)
```
Update 操作はスコープ外（最小サンプルのため）。

---

## SQLite テーブル定義

```sql
CREATE TABLE IF NOT EXISTS Items (
    Id        INTEGER  PRIMARY KEY AUTOINCREMENT,
    Title     TEXT     NOT NULL,
    Memo      TEXT,
    CreatedAt TEXT     NOT NULL   -- ISO 8601 UTC文字列 ("yyyy-MM-ddTHH:mm:ssZ")
);
```

**型マッピング（SQLite ↔ C#）**:
| SQLite 型 | C# 型 | 備考 |
|-----------|-------|------|
| `INTEGER` | `int` | Dapper が自動マッピング |
| `TEXT` | `string` / `string?` | - |
| `TEXT`（日時） | `DateTime` | Dapper でカスタム型ハンドラーを使用、または `string` で受けて変換 |

---

## Application Layer — ViewModel State（UI 表示用）

ViewModel は `Item` エンティティをそのまま公開せず、表示・操作に特化した状態を保持する。

### MainViewModel（`ViewModels/MainViewModel.cs`）

| プロパティ | 型 | 役割 |
|------------|-----|------|
| `Items` | `ObservableCollection<Item>` | 一覧に表示するアイテムのコレクション |
| `SelectedItem` | `Item?` | 一覧で選択中のアイテム（null = 未選択） |
| `InputTitle` | `string?` | 入力フォームのタイトルフィールド |
| `InputMemo` | `string?` | 入力フォームのメモフィールド |
| `ErrorMessage` | `string?` | 現在表示中のエラーメッセージ（インライン表示用） |
| `IsBusy` | `bool` | DB 操作中のローディング状態フラグ |

### コマンド

| コマンド名 | CanExecute | 役割 |
|------------|------------|------|
| `AddItemCommand` | `InputTitle` が 1 文字以上かつ `!IsBusy` | フォーム内容を DB に登録 |
| `DeleteItemCommand` | `SelectedItem != null` かつ `!IsBusy` | 選択アイテムを DB から削除 |

---

## Relationships

本サンプルは単一エンティティのため、リレーションシップはなし。

---

## Repository Interface

```
IItemRepository
├── GetAllAsync() → IEnumerable<Item>     // 一覧取得（全件）
├── AddAsync(item)  → Item               // 登録（採番後の Item を返す）
└── DeleteAsync(id) → void               // 削除
```

実装クラス: `Repositories/SqliteItemRepository.cs`  
初期化責務: コンストラクタで `CREATE TABLE IF NOT EXISTS` を実行
