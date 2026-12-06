using System;
using System.Collections.Generic;
using UnityEngine;

namespace PicPair.Services
{
    public enum Lang { En = 0, Vi = 1 }

    /// <summary>English / Vietnamese strings. Add a key here and use Loc.T("key").</summary>
    public static class Loc
    {
        public static event Action Changed;
        public static Lang Current { get; private set; } = Lang.En;

        public static void Set(Lang lang)
        {
            if (Current == lang) return;
            Current = lang;
            Changed?.Invoke();
        }

        public static void Init(Lang lang) => Current = lang;

        public static Lang SystemDefault => Application.systemLanguage == SystemLanguage.Vietnamese ? Lang.Vi : Lang.En;

        public static string T(string key)
        {
            if (Table.TryGetValue(key, out var pair)) return Current == Lang.Vi ? pair.vi : pair.en;
            return key;
        }

        public static string T(string key, params object[] args) => string.Format(T(key), args);

        private static readonly Dictionary<string, (string en, string vi)> Table = new Dictionary<string, (string, string)>
        {
            ["play"] = ("Play", "Chơi"),
            ["levels"] = ("Levels", "Màn chơi"),
            ["my_photos"] = ("My Photos", "Ảnh của tôi"),
            ["settings"] = ("Settings", "Cài đặt"),
            ["tagline"] = ("Match the cuties, or your own photos!", "Nối thú cưng, hoặc chính ảnh của bạn!"),
            ["level_n"] = ("Level {0}", "Màn {0}"),
            ["score"] = ("Score", "Điểm"),
            ["combo"] = ("Combo x{0}", "Combo x{0}"),
            ["hint"] = ("Hint", "Gợi ý"),
            ["shuffle"] = ("Shuffle", "Xáo"),
            ["freeze"] = ("Freeze time", "Đóng băng thời gian"),
            ["paused"] = ("Paused", "Tạm dừng"),
            ["resume"] = ("Resume", "Tiếp tục"),
            ["restart"] = ("Restart", "Chơi lại"),
            ["home"] = ("Home", "Trang chủ"),
            ["next"] = ("Next", "Màn tiếp"),
            ["retry"] = ("Retry", "Thử lại"),
            ["win_title"] = ("Level Clear!", "Qua màn!"),
            ["lose_title"] = ("Time's Up!", "Hết giờ!"),
            ["lose_body"] = ("So close! Want 30 more seconds?", "Tiếc quá! Thêm 30 giây nhé?"),
            ["revive"] = ("+30s", "+30 giây"),
            ["best"] = ("Best", "Kỷ lục"),
            ["time_left"] = ("Time left", "Thời gian còn"),
            ["sound"] = ("Sound", "Âm thanh"),
            ["music"] = ("Music", "Nhạc nền"),
            ["vibration"] = ("Vibration", "Rung"),
            ["language"] = ("Language", "Ngôn ngữ"),
            ["reset_progress"] = ("Reset progress", "Xóa tiến trình"),
            ["reset_confirm"] = ("Erase all levels and stars? Your photos are kept.", "Xóa toàn bộ màn và sao? Ảnh của bạn vẫn được giữ."),
            ["yes"] = ("Yes", "Đồng ý"),
            ["no"] = ("No", "Không"),
            ["ok"] = ("OK", "OK"),
            ["close"] = ("Close", "Đóng"),
            ["locked"] = ("Locked", "Chưa mở"),
            ["no_moves"] = ("No moves left, shuffling!", "Hết nước đi, tự xáo lại!"),
            ["no_hints"] = ("No hints left", "Hết lượt gợi ý"),
            ["bonus_hint"] = ("+1 Hint!", "+1 Gợi ý!"),
            ["time_bonus"] = ("+{0}s", "+{0} giây"),
            ["time_penalty"] = ("-{0}s", "-{0} giây"),
            ["generating"] = ("Building level...", "Đang tạo màn..."),
            ["new_mechanic"] = ("New twist!", "Cơ chế mới!"),
            ["got_it"] = ("Got it!", "Đã hiểu!"),
            ["phase_0"] = ("Classic", "Cổ điển"),
            ["phase_1"] = ("Falling", "Rơi xuống"),
            ["phase_2"] = ("Sliding", "Trượt ngang"),
            ["phase_3"] = ("Squeeze", "Dồn ép"),
            ["phase_4"] = ("Chaos", "Hỗn loạn"),
            ["phase_desc_0"] = ("Connect two matching tiles with a line that turns at most twice.", "Nối hai ô giống nhau bằng đường gấp khúc tối đa 2 lần."),
            ["phase_desc_1"] = ("After each match, tiles above fall down into the gaps.", "Sau mỗi lần ăn, các ô phía trên rơi xuống lấp chỗ trống."),
            ["phase_desc_2"] = ("Tiles now slide sideways to fill the gaps.", "Giờ các ô trượt ngang để lấp chỗ trống."),
            ["phase_desc_3"] = ("Tiles squeeze toward the middle or spread to the edges.", "Các ô dồn vào giữa hoặc tản ra mép bàn."),
            ["phase_desc_4"] = ("Any rule can appear! Watch out for stones and ice.", "Mọi luật đều có thể xuất hiện! Coi chừng đá và băng."),
            ["ice_tip"] = ("Frozen tiles can't be picked. Match a pair next to them to break the ice.", "Ô đóng băng không chọn được. Ăn một cặp kề bên để phá băng."),
            ["ice_title"] = ("Ice tiles", "Ô đóng băng"),
            ["stone_title"] = ("Stones", "Ô đá"),
            ["stone_tip"] = ("Stones block the way and never move.", "Đá chặn đường và không bao giờ di chuyển."),
            ["shift_None"] = ("Tiles stay put", "Ô đứng yên"),
            ["shift_Down"] = ("Tiles fall down", "Ô rơi xuống"),
            ["shift_Up"] = ("Tiles float up", "Ô bay lên"),
            ["shift_Left"] = ("Tiles slide left", "Ô trượt sang trái"),
            ["shift_Right"] = ("Tiles slide right", "Ô trượt sang phải"),
            ["shift_CenterH"] = ("Squeeze to the middle", "Dồn vào giữa"),
            ["shift_OutwardH"] = ("Spread to the sides", "Tản ra hai bên"),
            ["shift_CenterV"] = ("Squeeze to the center line", "Dồn vào đường giữa"),
            ["shift_OutwardV"] = ("Spread to top and bottom", "Tản lên trên và xuống dưới"),
            ["photos_title"] = ("My Photos", "Ảnh của tôi"),
            ["photos_info"] = ("Add photos and they become tiles. Photos stay on this device only.", "Thêm ảnh để biến chúng thành ô hình. Ảnh chỉ lưu trên máy này."),
            ["add_photo"] = ("Add photos", "Thêm ảnh"),
            ["use_photos"] = ("Use my photos in levels", "Dùng ảnh của tôi khi chơi"),
            ["photos_empty"] = ("No photos yet. Tap \"Add photos\" to start!", "Chưa có ảnh nào. Bấm \"Thêm ảnh\" để bắt đầu!"),
            ["photos_count"] = ("{0} / {1} photos", "{0} / {1} ảnh"),
            ["photo_added"] = ("Added {0} photo(s)", "Đã thêm {0} ảnh"),
            ["photo_failed"] = ("Couldn't read that image", "Không đọc được ảnh này"),
            ["delete_photo"] = ("Delete this photo?", "Xóa ảnh này?"),
            ["open_folder"] = ("Import folder", "Thư mục nhập"),
            ["scan_folder"] = ("Scan folder", "Quét thư mục"),
            ["picker_unavailable"] = ("Photo picker isn't available on this device.", "Thiết bị này chưa hỗ trợ chọn ảnh."),
            ["stars_total"] = ("{0} stars", "{0} sao"),
            ["tap_to_continue"] = ("Tap to continue", "Chạm để tiếp tục"),
            ["perfect"] = ("Perfect!", "Hoàn hảo!"),
            ["great"] = ("Great!", "Tuyệt vời!"),
            ["nice"] = ("Nice!", "Tốt lắm!"),
            ["theme"] = ("Style", "Giao diện"),
            ["leaderboard"] = ("Leaderboard", "Bảng xếp hạng"),
            ["lb_empty"] = ("Clear a level to get on the board!", "Qua một màn để có tên trên bảng!"),
            ["lb_rank"] = ("Rank #{0}!", "Hạng #{0}!"),
            ["lb_best_level"] = ("Highest level", "Màn cao nhất"),
            ["lb_total_stars"] = ("Total stars", "Tổng sao"),
            ["lb_note"] = ("Saved on this device only", "Chỉ lưu trên máy này"),
            ["theme_title"] = ("Choose a style", "Chọn giao diện"),
            ["theme_applied"] = ("Style changed!", "Đã đổi giao diện!"),
            ["current"] = ("In use", "Đang dùng"),
        };
    }
}
