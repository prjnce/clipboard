namespace ClipboardHistory.Services;

public static class LocalizationService
{
    private static string _language = "vi";

    private static readonly Dictionary<string, Dictionary<string, string>> Texts = new()
    {
        ["vi"] = new()
        {
            ["app_running_title"] = "Clipboard History đang chạy",
            ["app_running_message"] = "Copy như bình thường. Nhấn {0} để mở danh sách history.",
            ["tray_open"] = "Mở history clipboard ({0})",
            ["tray_pause"] = "Tạm dừng lưu clipboard",
            ["tray_resume"] = "Tiếp tục lưu clipboard",
            ["tray_settings"] = "Cài đặt",
            ["tray_exit"] = "Thoát",
            ["main_help"] = "Copy bình thường để lưu history. Hotkey hiện tại: {0}. Nhấn 1-9 để paste nhanh.",
            ["main_status"] = "{0} item. Enter/double click: paste. 1-9: paste nhanh. Esc: ẩn.",
            ["main_export"] = "[↑] Xuất",
            ["main_import"] = "[↓] Nhập",
            ["main_clear"] = "[x] Xóa hết",
            ["main_settings"] = "[*] Cài đặt",
            ["menu_rename"] = "[T] Đổi title",
            ["menu_pin"] = "[P] Pin/Unpin",
            ["menu_detail"] = "[i] Chi tiết",
            ["menu_delete"] = "[x] Xóa",
            ["confirm_clear"] = "Xóa toàn bộ clipboard history?",
            ["confirm"] = "Xác nhận",
            ["backup_exported"] = "Đã xuất backup. File được bảo vệ bằng Windows user hiện tại.",
            ["settings_title"] = "Cài đặt",
            ["language"] = "Ngôn ngữ",
            ["hotkey"] = "Hotkey mở history",
            ["retention"] = "Số lượng history",
            ["auto_delete"] = "Tự xóa sau số ngày",
            ["paste_mode"] = "Chế độ paste",
            ["start_windows"] = "Chạy cùng Windows",
            ["pause_capture"] = "Tạm dừng lưu clipboard",
            ["skip_sensitive"] = "Bỏ qua nội dung có vẻ nhạy cảm",
            ["enable_logging"] = "Bật debug log",
            ["exclude_processes"] = "Bỏ qua process",
            ["exclude_titles"] = "Bỏ qua window title",
            ["reset_hotkey"] = "Reset hotkey",
            ["cancel"] = "Hủy",
            ["save"] = "Lưu",
            ["hotkey_status"] = "Hotkey hiện tại: {0}. Focus vào ô hotkey để chọn hotkey mới.",
            ["hotkey_listening"] = "Đang nghe phím. Hãy nhấn tổ hợp phím, ví dụ Ctrl+Shift+V.",
            ["hotkey_need_main"] = "Đang nghe phím. Hãy bấm thêm phím chính, ví dụ V.",
            ["hotkey_need_modifier"] = "Hotkey cần có Ctrl, Shift, Alt hoặc Win.",
            ["hotkey_selected"] = "Đã chọn hotkey: {0}. Bấm Lưu để áp dụng.",
            ["invalid_hotkey"] = "Hotkey không hợp lệ. Ví dụ: Ctrl+Shift+V",
            ["invalid_retention"] = "Số lượng history phải lớn hơn 0.",
            ["invalid_auto_delete"] = "Auto delete days phải là số >= 0.",
            ["settings_save_error"] = "Không lưu được settings",
            ["rename_title"] = "Đổi title",
            ["title_label"] = "Title",
            ["set_title"] = "Set title",
            ["untitled"] = "[Untitled]",
            ["detail_title"] = "Chi tiết clipboard"
        },
        ["en"] = new()
        {
            ["app_running_title"] = "Clipboard History is running",
            ["app_running_message"] = "Copy normally. Press {0} to open history.",
            ["tray_open"] = "Open clipboard history ({0})",
            ["tray_pause"] = "Pause capture",
            ["tray_resume"] = "Resume capture",
            ["tray_settings"] = "Settings",
            ["tray_exit"] = "Exit",
            ["main_help"] = "Copy normally to save history. Current hotkey: {0}. Press 1-9 for quick paste.",
            ["main_status"] = "{0} items. Enter/double click: paste. 1-9: quick paste. Esc: hide.",
            ["main_export"] = "[↑] Export",
            ["main_import"] = "[↓] Import",
            ["main_clear"] = "[x] Clear",
            ["main_settings"] = "[*] Settings",
            ["menu_rename"] = "[T] Rename title",
            ["menu_pin"] = "[P] Pin/Unpin",
            ["menu_detail"] = "[i] Detail",
            ["menu_delete"] = "[x] Delete",
            ["confirm_clear"] = "Clear all clipboard history?",
            ["confirm"] = "Confirm",
            ["backup_exported"] = "Backup exported. The file is protected by the current Windows user.",
            ["settings_title"] = "Settings",
            ["language"] = "Language",
            ["hotkey"] = "Hotkey for history",
            ["retention"] = "Retention limit",
            ["auto_delete"] = "Auto delete days",
            ["paste_mode"] = "Paste mode",
            ["start_windows"] = "Start with Windows",
            ["pause_capture"] = "Pause capture",
            ["skip_sensitive"] = "Skip sensitive-looking clipboard text",
            ["enable_logging"] = "Enable debug logging",
            ["exclude_processes"] = "Exclude processes",
            ["exclude_titles"] = "Exclude window titles",
            ["reset_hotkey"] = "Reset hotkey",
            ["cancel"] = "Cancel",
            ["save"] = "Save",
            ["hotkey_status"] = "Current hotkey: {0}. Focus the hotkey box to choose a new one.",
            ["hotkey_listening"] = "Listening. Press a shortcut, for example Ctrl+Shift+V.",
            ["hotkey_need_main"] = "Listening. Press a main key, for example V.",
            ["hotkey_need_modifier"] = "Hotkey must include Ctrl, Shift, Alt, or Win.",
            ["hotkey_selected"] = "Selected hotkey: {0}. Press Save to apply.",
            ["invalid_hotkey"] = "Invalid hotkey. Example: Ctrl+Shift+V",
            ["invalid_retention"] = "Retention limit must be greater than 0.",
            ["invalid_auto_delete"] = "Auto delete days must be >= 0.",
            ["settings_save_error"] = "Could not save settings",
            ["rename_title"] = "Rename title",
            ["title_label"] = "Title",
            ["set_title"] = "Set title",
            ["untitled"] = "[Untitled]",
            ["detail_title"] = "Clipboard Detail"
        },
        ["ja"] = new()
        {
            ["app_running_title"] = "Clipboard History は実行中です",
            ["app_running_message"] = "通常どおりコピーしてください。{0} で履歴を開きます。",
            ["tray_open"] = "クリップボード履歴を開く ({0})",
            ["tray_pause"] = "保存を一時停止",
            ["tray_resume"] = "保存を再開",
            ["tray_settings"] = "設定",
            ["tray_exit"] = "終了",
            ["main_help"] = "通常どおりコピーすると履歴に保存されます。現在のホットキー: {0}。1-9 でクイック貼り付け。",
            ["main_status"] = "{0} 件。Enter/ダブルクリック: 貼り付け。1-9: クイック貼り付け。Esc: 非表示。",
            ["main_export"] = "[↑] エクスポート",
            ["main_import"] = "[↓] インポート",
            ["main_clear"] = "[x] すべて削除",
            ["main_settings"] = "[*] 設定",
            ["menu_rename"] = "[T] タイトル変更",
            ["menu_pin"] = "[P] ピン/解除",
            ["menu_detail"] = "[i] 詳細",
            ["menu_delete"] = "[x] 削除",
            ["confirm_clear"] = "すべてのクリップボード履歴を削除しますか？",
            ["confirm"] = "確認",
            ["backup_exported"] = "バックアップをエクスポートしました。このファイルは現在の Windows ユーザーで保護されています。",
            ["settings_title"] = "設定",
            ["language"] = "言語",
            ["hotkey"] = "履歴を開くホットキー",
            ["retention"] = "履歴の保持数",
            ["auto_delete"] = "自動削除日数",
            ["paste_mode"] = "貼り付けモード",
            ["start_windows"] = "Windows 起動時に開始",
            ["pause_capture"] = "保存を一時停止",
            ["skip_sensitive"] = "機密らしいテキストを保存しない",
            ["enable_logging"] = "デバッグログを有効化",
            ["exclude_processes"] = "除外プロセス",
            ["exclude_titles"] = "除外ウィンドウタイトル",
            ["reset_hotkey"] = "ホットキーをリセット",
            ["cancel"] = "キャンセル",
            ["save"] = "保存",
            ["hotkey_status"] = "現在のホットキー: {0}。入力欄にフォーカスして新しいホットキーを選択します。",
            ["hotkey_listening"] = "キー入力待ちです。例: Ctrl+Shift+V。",
            ["hotkey_need_main"] = "キー入力待ちです。V などのメインキーを押してください。",
            ["hotkey_need_modifier"] = "Ctrl、Shift、Alt、Win のいずれかが必要です。",
            ["hotkey_selected"] = "選択されたホットキー: {0}。保存を押すと適用されます。",
            ["invalid_hotkey"] = "無効なホットキーです。例: Ctrl+Shift+V",
            ["invalid_retention"] = "履歴の保持数は 1 以上にしてください。",
            ["invalid_auto_delete"] = "自動削除日数は 0 以上にしてください。",
            ["settings_save_error"] = "設定を保存できません",
            ["rename_title"] = "タイトル変更",
            ["title_label"] = "タイトル",
            ["set_title"] = "タイトル設定",
            ["untitled"] = "[Untitled]",
            ["detail_title"] = "クリップボード詳細"
        }
    };

    public static void SetLanguage(string? language)
    {
        _language = Texts.ContainsKey(language ?? string.Empty) ? language! : "vi";
    }

    public static string T(string key)
    {
        return Texts.TryGetValue(_language, out var languageTexts) && languageTexts.TryGetValue(key, out var text)
            ? text
            : Texts["vi"].GetValueOrDefault(key, key);
    }

    public static string Format(string key, params object[] args)
    {
        return string.Format(T(key), args);
    }
}
