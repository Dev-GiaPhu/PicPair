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
            ["main_menu"] = ("Main menu", "Về menu chính"),
            ["leave_level"] = ("Go back to the main menu? Progress in this level will be lost.", "Về menu chính? Tiến độ của màn đang chơi sẽ mất."),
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
            ["reset_confirm"] = ("Erase all levels and stars in both modes? Your photos are kept.", "Xóa toàn bộ màn và sao của cả 2 chế độ? Ảnh của bạn vẫn được giữ."),
            ["yes"] = ("Yes", "Đồng ý"),
            ["no"] = ("No", "Không"),
            ["ok"] = ("OK", "OK"),
            ["close"] = ("Close", "Đóng"),
            ["locked"] = ("Locked", "Chưa mở"),
            ["no_moves"] = ("No moves left, shuffling!", "Hết nước đi, tự xáo lại!"),
            ["no_hints"] = ("No hints left", "Hết lượt gợi ý"),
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
            ["ice_tip"] = ("A locked tile shows its picture but can't be picked yet. Match a pair right next to it (above, below, left or right) to open the lock.", "Ô có ổ khóa vẫn thấy rõ hình nhưng chưa chọn được. Ăn một cặp nằm sát bên nó (trên, dưới, trái, phải) để mở khóa."),
            ["ice_title"] = ("Locked tiles", "Ô bị khóa"),
            ["pair_lock_refuse"] = ("Locked! Match a pair right next to it to open it.", "Ô bị khóa! Ăn một cặp sát bên để mở."),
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
            ["photos_info"] = ("Photos stay on this device only.", "Ảnh chỉ lưu trên máy này."),
            ["add_photo"] = ("Add photos", "Thêm ảnh"),
            ["photos_empty"] = ("No photos in this set yet. Tap \"Add photos\"!", "Bộ này chưa có ảnh. Bấm \"Thêm ảnh\"!"),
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
            ["mode_pair"] = ("Pair Link", "Nối cặp"),
            ["mode_match3"] = ("Swap 3", "Ghép 3"),
            ["mode_pair_desc"] = ("Link two matching pictures by the classic link rules.", "Nối hai hình giống nhau theo luật nối cổ điển."),
            ["mode_match3_desc"] = ("Swap neighbours to line up 3 of a kind.", "Đổi chỗ để xếp 3 con cùng loại."),
            ["menu_kicker"] = ("PUZZLE GAME", "TRÒ CHƠI GIẢI ĐỐ"),
            ["choose_mode"] = ("CHOOSE A MODE", "CHỌN CHẾ ĐỘ CHƠI"),
            ["play_now"] = ("Play now", "Chơi ngay"),
            ["tag_match3"] = ("MATCH-3", "GHÉP 3"),
            ["tag_pair"] = ("CLASSIC", "CỔ ĐIỂN"),
            ["level_map"] = ("Levels", "Bản đồ màn"),
            ["moves"] = ("Moves", "Lượt"),
            ["goal"] = ("Goal", "Mục tiêu"),
            ["goal_score"] = ("Score", "Đạt điểm"),
            ["goal_collect"] = ("Collect", "Thu thập"),
            ["goal_ice"] = ("Break the ice", "Phá băng"),
            ["goal_lock"] = ("Unlock", "Mở khóa"),
            ["extra_moves"] = ("+3 moves", "+3 lượt"),
            ["out_of_moves"] = ("Out of moves!", "Hết lượt!"),
            ["m3_lose_body"] = ("So close! Want 5 more moves?", "Tiếc quá! Thêm 5 lượt nhé?"),
            ["revive_moves"] = ("+5 moves", "+5 lượt"),
            ["moves_left"] = ("{0} moves left!", "Còn {0} lượt!"),
            ["bonus_moves"] = ("Bonus +{0}", "Thưởng +{0}"),
            ["praise_1"] = ("Sweet!", "Hay lắm!"),
            ["praise_2"] = ("Awesome!", "Tuyệt vời!"),
            ["praise_3"] = ("Unstoppable!", "Không thể cản!"),
            ["m3_title"] = ("Swap 3", "Ghép 3"),
            ["m3_tip"] = ("Drag a tile onto its neighbour (or tap one, then the other) to swap them. Line up 3 or more of the same picture!", "Kéo một ô sang ô bên cạnh (hoặc chạm ô này rồi ô kia) để đổi chỗ. Xếp 3 ô giống nhau trở lên thành hàng!"),
            ["m3_collect_tip"] = ("Clear the pictures shown on the left before your moves run out.", "Ăn đủ số con thú ghi bên trái trước khi hết lượt."),
            ["m3_block_tip"] = ("Ice blocks are not tiles: they never move, nothing falls through them and they can't be swapped. Clear a tile right next to a block to crack it. Thick blocks (with snow on top) take 2 hits.", "Khối băng không phải ô thú: nó đứng yên, chặn ô rơi xuống và không đổi chỗ được. Ăn ô nằm sát bên khối băng để làm vỡ nó. Khối băng dày (có tuyết phủ) cần 2 lần."),
            ["m3_lock_tip"] = ("A locked tile is still a normal tile, you can see what it is, but it can't be moved. Make a line that includes it to open the lock and clear it. Gold double chains need 2 lines.", "Ô bị khóa vẫn là ô thú, nhìn rõ là con gì nhưng không kéo đổi chỗ được. Xếp hàng có chính ô đó để mở khóa và ăn nó. Khóa vàng 2 xích cần ăn 2 lần."),
            ["m3_block_refuse"] = ("Ice blocks don't move. Clear a tile next to it!", "Khối băng đứng yên. Ăn ô sát bên để phá!"),
            ["m3_lock_refuse"] = ("Locked tiles can't move. Line it up to unlock it!", "Ô bị khóa không đổi chỗ được. Xếp hàng có nó để mở!"),
            ["m3_specials"] = ("Special tiles", "Ô đặc biệt"),
            ["m3_specials_tip"] = ("4 in a row makes an arrow tile, an L or T makes a bomb, 5 in a row makes a rainbow star (swap it with a tile to clear that whole kind). A special goes off when it is part of a line. Swap two specials together to set off both!", "Xếp 4: ra ô mũi tên. Xếp chữ L hoặc T: ra ô bom. Xếp 5: ra sao cầu vồng (đổi với con nào thì xóa hết con đó). Ô đặc biệt nổ khi nằm trong hàng được ăn. Đổi 2 ô đặc biệt với nhau để nổ cả hai!"),
            ["sp_lineh"] = ("Clears row", "Xóa hàng"),
            ["sp_linev"] = ("Clears column", "Xóa cột"),
            ["sp_bomb"] = ("3x3 blast", "Nổ 3x3"),
            ["sp_rainbow"] = ("Clears a kind", "Xóa 1 loại"),
            ["choose_set"] = ("Choose pictures", "Chọn bộ ảnh"),
            ["manage_sets"] = ("My photos", "Quản lý ảnh"),
            ["animals"] = ("Animals", "Thú cưng"),
            ["n_pictures"] = ("{0} pictures", "{0} hình"),
            ["n_photos"] = ("{0} photos", "{0} ảnh"),
            ["set_empty"] = ("Empty: animals only", "Trống: chỉ dùng thú"),
            ["photo_sets"] = ("Photo sets", "Bộ ảnh"),
            ["new_set"] = ("New set", "Bộ mới"),
            ["rename"] = ("Rename", "Đổi tên"),
            ["delete_set"] = ("Delete the set \"{0}\" and all its photos?", "Xóa bộ \"{0}\" và toàn bộ ảnh trong đó?"),
            ["photo_set_n"] = ("Photos {0}", "Bộ ảnh {0}"),
            ["no_sets"] = ("No photo sets yet. Make one and add your photos!", "Chưa có bộ ảnh nào. Tạo một bộ rồi thêm ảnh của bạn!"),
            ["too_many_sets"] = ("You can have up to {0} sets", "Tối đa {0} bộ ảnh"),
            ["name_hint"] = ("Set name", "Tên bộ ảnh"),
        };
    }
}
