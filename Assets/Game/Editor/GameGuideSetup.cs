using System.Collections.Generic;
using System.IO;
using DungeonMerchant.UI;
using UnityEditor;
using UnityEngine;

namespace DungeonMerchant.EditorTools
{
    /// <summary>
    /// Builds Resources/GameGuide.asset: the guide pages shown after the intro (F1 in game)
    /// and the first-time hint texts. "Create" keeps edits made in the Inspector and only
    /// adds what is missing; "Reset" rewrites everything with the default text.
    /// </summary>
    public static class GameGuideSetup
    {
        private const string AssetPath = "Assets/Game/Resources/GameGuide.asset";
        private const string Gold = "<color=#E8C46A>";
        private const string End = "</color>";

        [MenuItem("Dungeon Merchant/Guide/Create Guide Content")]
        public static void Create() => Build(false);

        [MenuItem("Dungeon Merchant/Guide/Reset Guide Content To Default")]
        public static void Reset()
        {
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Reset guide content",
                "Rewrite every guide page and hint with the default text? Edits made in the Inspector are lost.", "Reset", "Cancel"))
                return;
            Build(true);
        }

        private static void Build(bool reset)
        {
            var content = AssetDatabase.LoadAssetAtPath<GameGuideContent>(AssetPath);
            if (content == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
                content = ScriptableObject.CreateInstance<GameGuideContent>();
                AssetDatabase.CreateAsset(content, AssetPath);
                reset = true;
            }

            Undo.RecordObject(content, "Guide content");
            int addedHints = 0;
            if (reset || content.pages == null || content.pages.Length == 0) content.pages = DefaultPages();
            var hints = new List<GameGuideContent.Hint>();
            if (!reset && content.hints != null) hints.AddRange(content.hints);
            foreach (var hint in DefaultHints())
            {
                if (hints.Exists(h => h != null && h.id == hint.id)) continue;
                hints.Add(hint);
                addedHints++;
            }
            content.hints = hints.ToArray();

            EditorUtility.SetDirty(content);
            AssetDatabase.SaveAssetIfDirty(content);
            Debug.Log($"Guide content ready: {content.pages.Length} pages, {content.hints.Length} hints ({addedHints} added) at {AssetPath}.");
        }

        private static GameGuideContent.Page Page(string tab, string title, string body) =>
            new GameGuideContent.Page { tab = tab, title = title, body = body };

        private static GameGuideContent.Hint Hint(string id, string title, string body) =>
            new GameGuideContent.Hint { id = id, title = title, body = body };

        private static GameGuideContent.Page[] DefaultPages() => new[]
        {
            Page("CỐT TRUYỆN", "Kẻ lữ thương lạc lối",
                "Bạn là một thương nhân lang bạt. Trên đường buôn, đoàn của bạn bị phục kích và một luồng ma lực cuốn bạn tới " +
                Gold + "Sảnh Cây Cổ Thụ" + End + " – vùng đất an toàn cuối cùng giữa thế giới bị nguyền rủa.\n\n" +
                "Ở trung tâm sảnh là " + Gold + "Cổng Hồi Hương" + End + ", con đường duy nhất trở về. Cánh cổng bị khóa bởi " +
                Gold + "năm tầng phong ấn" + End + ", mỗi tầng do chúa tể của một hầm ngục canh giữ. Những lối duy nhất còn mở đều dẫn xuống lòng đất.\n\n" +
                "Hãy chiến đấu, thu thập chiến lợi phẩm, buôn bán, rèn trang bị và học phép thuật để đủ mạnh phá từng tầng phong ấn:\n" +
                "• " + Gold + "Hầm Mộ Vong Hồn" + End + " – từ cấp 1\n" +
                "• " + Gold + "Tàn Tích Đầm Lầy" + End + " – từ cấp 8\n" +
                "• Ngục Hắc Viêm (cấp 15), Điện Huyết Nguyệt (cấp 22), Vực Ma Nhãn Hư Vô (cấp 30) – <i>sắp ra mắt</i>\n\n" +
                "Mỗi chúa tể ngã xuống, Cổng Hồi Hương lại yếu đi một tầng. Hành trình về nhà bắt đầu từ đây."),

            Page("ĐIỀU KHIỂN", "Phím điều khiển",
                Gold + "Di chuyển" + End + "\n" +
                "• Đi lại: <b>WASD</b> hoặc <b>phím mũi tên</b>\n" +
                "• Chạy nhanh: giữ {Sprint}  •  Lướt né: {Dodge}  •  Nhảy: {Jump}\n\n" +
                Gold + "Chiến đấu" + End + "\n" +
                "• Đánh thường: {Attack} – đòn đánh và chiêu đánh xa bay theo hướng con trỏ chuột\n" +
                "• Kỹ năng vũ khí: {WeaponSkill}  •  Đổi vũ khí: {SwapWeapon} hoặc lăn chuột\n" +
                "• Phép thuật / chiêu thức: {Skill1} {Skill2} {Skill3} {Skill4}\n" +
                "• Dùng nhanh vật phẩm: {QuickItem1} {QuickItem2} {QuickItem3} {QuickItem4}\n\n" +
                Gold + "Tương tác & giao diện" + End + "\n" +
                "• Tương tác / nhặt đồ / mở bia đá: {Interact}\n" +
                "• Túi đồ: {UI/Inventory}  •  Nhân vật: {UI/Character}  •  Bản đồ: {UI/Map}\n" +
                "• Tạm dừng / menu: {UI/Pause} hoặc {UI/Cancel}  •  Phóng to / thu nhỏ: {ZoomIn} / {ZoomOut}\n" +
                "• Mở lại sổ tay này: <b>F1</b>\n\n" +
                "Có thể đổi phím trong <b>Cài đặt</b>. Sổ tay luôn hiển thị phím bạn đang dùng."),

            Page("SẢNH & BIA ĐÁ", "Sảnh Cây Cổ Thụ",
                "Sảnh là vùng an toàn: quái vật không vào được. Đến gần một bia đá và bấm {Interact} để mở dịch vụ.\n\n" +
                "• " + Gold + "Bia Nhiệm Vụ" + End + " – nhận nhiệm vụ và lĩnh thưởng vàng, kinh nghiệm.\n" +
                "• " + Gold + "Bia Giao Thương" + End + " – mua, bán và trao đổi vật phẩm.\n" +
                "• " + Gold + "Bia Lò Rèn" + End + " – chế tạo, cường hóa và sửa trang bị. Vũ khí mất độ bền khi chiến đấu.\n" +
                "• " + Gold + "Bia Chiến Lược" + End + " – cộng điểm tiềm năng trên Lưới Mạng Nhện (Tấn Công, Chí Mạng, Nhanh Nhẹn, Sinh Lực, Phòng Thủ, Tinh Thần, Thể Lực) và mở kỹ năng vũ khí.\n" +
                "• " + Gold + "Bia Phép Thuật" + End + " – học phép và gắn vào ô {Skill1}–{Skill4}.\n" +
                "• " + Gold + "Quảng Trường Tưởng Niệm / Cổng Dịch Chuyển" + End + " – mở bản đồ thế giới để vào hầm ngục.\n\n" +
                "Quanh sảnh là bốn miền " + Gold + "Xuân, Hạ, Thu, Đông" + End + ": hái nguyên liệu, săn trại quái để lấy kinh nghiệm và vật liệu rèn. " +
                "Quái và nguyên liệu sẽ hồi lại sau một lúc. Cổng của mỗi miền đưa bạn về sảnh."),

            Page("HẦM NGỤC", "Phá phong ấn",
                Gold + "Hầm Mộ Vong Hồn" + End + " (cấp 1)\n" +
                "• Hầm mộ chìm trong bóng tối: nhặt " + Gold + "đốm sáng" + End + " để nới rộng tầm nhìn, " + Gold + "Lõi Lửa Xanh" + End + " giữ cho ánh sáng không tắt.\n" +
                "• Hạ " + Gold + "4 hộ vệ" + End + " để lấy 4 Ấn, rồi dâng Ấn lên ngai để triệu hồi " + Gold + "Lãnh Chúa Vực Thẳm" + End + ".\n" +
                "• Đài nghỉ hồi một phần máu và mana; rương cổ chứa vàng và bình mana.\n" +
                "• Gục ngã trong hầm, tiến độ của lượt đó sẽ bắt đầu lại.\n\n" +
                Gold + "Tàn Tích Đầm Lầy" + End + " (cấp 8)\n" +
                "• Tìm " + Gold + "Ấn Phong Ấn" + End + " ở Điện Thờ phía Tây để mở các cánh cổng đá.\n" +
                "• Bàn thờ hồi phục giúp bạn hồi sức; rương báu nằm rải rác khắp tàn tích.\n" +
                "• " + Gold + "Cự Thần Đầm Lầy" + End + " canh giữ lối ra – hạ nó để phá tầng phong ấn thứ hai.\n\n" +
                "Thắng trận, bạn có thể về trang chủ hoặc quay lại bản đồ hầm ngục để đi tiếp."),

            Page("MẸO", "Mẹo sống sót",
                "• Đặt bình máu và bình mana vào ô dùng nhanh {QuickItem1}–{QuickItem4} trước khi vào hầm.\n" +
                "• Quan sát quái vật vung tay hoặc tụ phép rồi " + Gold + "lướt né" + End + " bằng {Dodge}. Chạy, lướt và chiêu vũ khí tiêu hao thể lực.\n" +
                "• Mỗi lần " + Gold + "lên cấp" + End + " bạn nhận điểm tiềm năng – nhớ ghé Bia Chiến Lược để cộng.\n" +
                "• Sửa vũ khí ở Bia Lò Rèn khi độ bền thấp; vũ khí hỏng đánh yếu hẳn.\n" +
                "• Bán bớt nguyên liệu thừa ở Bia Giao Thương để có vàng mua trang bị tốt hơn.\n" +
                "• Cung và phép đánh xa bay theo hướng chuột: giữ khoảng cách với quái mạnh.\n" +
                "• Tiến độ được lưu tự động. Có thể lưu và thoát qua menu {UI/Pause}.\n\n" +
                "Khi gặp vật phẩm hay công trình mới, một " + Gold + "thẻ hướng dẫn" + End + " sẽ hiện ở bên trái màn hình. Bấm <b>F1</b> bất cứ lúc nào để mở lại sổ tay."),
        };

        private static IEnumerable<GameGuideContent.Hint> DefaultHints() => new[]
        {
            Hint("scene-Gameplay", "Sảnh Cây Cổ Thụ",
                "Đây là vùng an toàn. Đi tới các bia đá và bấm {Interact} để nhận nhiệm vụ, mua bán, rèn đồ, cộng điểm và học phép. " +
                "Vào hầm ngục qua Quảng Trường Tưởng Niệm. Bấm <b>F1</b> để xem lại sổ tay."),
            Hint("scene-Level01_Crypt", "Hầm Mộ Vong Hồn",
                "Nhặt đốm sáng để giữ tầm nhìn. Hạ 4 hộ vệ để lấy 4 Ấn rồi dâng lên ngai để gọi chúa tể. Bình máu: {QuickItem1}, bình mana: {QuickItem2}."),
            Hint("scene-level2_v2", "Tàn Tích Đầm Lầy",
                "Các cổng đá bị phong ấn. Tìm Ấn Phong Ấn ở Điện Thờ phía Tây, dùng bàn thờ để hồi sức và hạ Cự Thần Đầm Lầy ở lối ra."),
            Hint("outdoor", "Miền hoang dã",
                "Bạn vừa đặt chân tới một miền mới. Hái nguyên liệu và săn trại quái để lấy kinh nghiệm, vật liệu. Quái sẽ hồi lại sau một lúc; cổng miền đưa bạn về sảnh."),

            Hint("stele-quest", "Bia Nhiệm Vụ",
                "Nhận nhiệm vụ tại đây, hoàn thành mục tiêu rồi quay lại để lĩnh vàng và kinh nghiệm."),
            Hint("stele-trade", "Bia Giao Thương",
                "Mua trang bị, bán vật phẩm thừa hoặc trao đổi nguyên liệu. Số vàng đang có hiện ở khung nhân vật góc trên trái."),
            Hint("stele-forge", "Bia Lò Rèn",
                "Chế tạo trang bị từ nguyên liệu, cường hóa để tăng chỉ số và sửa vũ khí khi độ bền xuống thấp."),
            Hint("stele-combat", "Bia Chiến Lược",
                "Dùng điểm tiềm năng nhận khi lên cấp để cộng chỉ số trên Lưới Mạng Nhện và mở kỹ năng vũ khí ({WeaponSkill})."),
            Hint("stele-magic", "Bia Phép Thuật",
                "Học phép mới và gắn vào ô {Skill1}–{Skill4}. Phép tiêu hao mana và có thời gian hồi chiêu."),
            Hint("stele-memorial", "Cổng Dịch Chuyển",
                "Chọn hầm ngục trên bản đồ thế giới. Hầm ngục khóa sẽ mở khi bạn đạt đủ cấp yêu cầu."),

            Hint("pickup-item", "Nhặt vật phẩm",
                "Vật phẩm đã vào túi đồ. Bấm {UI/Inventory} để xem, trang bị hoặc dùng. Đồ không cần có thể bán ở Bia Giao Thương."),
            Hint("pickup-gold", "Vàng",
                "Vàng dùng để mua đồ, rèn và sửa trang bị. Nhặt vàng rơi từ quái và rương."),
            Hint("forage", "Hái lượm",
                "Nguyên liệu tự nhiên dùng để rèn và chế tạo. Cây cỏ sẽ mọc lại sau một thời gian."),
            Hint("consumable", "Dùng vật phẩm",
                "Bình thuốc hồi máu hoặc mana ngay lập tức. Đặt chúng vào ô {QuickItem1}–{QuickItem4} để dùng nhanh khi chiến đấu."),
            Hint("level-up", "Lên cấp!",
                "Bạn nhận thêm điểm tiềm năng. Hãy ghé Bia Chiến Lược ở sảnh để cộng chỉ số. Cấp cao hơn còn mở khóa hầm ngục mới."),
            Hint("chest", "Rương báu",
                "Rương chứa vàng và vật phẩm. Mỗi rương chỉ mở được một lần."),
            Hint("altar", "Bàn thờ hồi phục",
                "Bàn thờ hồi máu và mana cho bạn. Hãy dùng trước khi đối đầu chúa tể."),
            Hint("level2-seal-key", "Ấn Phong Ấn",
                "Bạn đã có Ấn Phong Ấn. Mang nó tới các cổng đá bị khóa để mở đường tiến sâu vào tàn tích."),
            Hint("crypt-seal", "Ấn hộ vệ",
                "Bạn đã nhận một Ấn. Gom đủ 4 Ấn rồi dâng lên ngai giữa hầm mộ để triệu hồi Lãnh Chúa Vực Thẳm."),
            Hint("crypt-light", "Ánh sáng",
                "Ánh sáng nới rộng tầm nhìn nhưng sẽ dần yếu đi. Nhặt thêm đốm sáng, còn Lõi Lửa Xanh giữ cho nó không tắt hẳn."),
            Hint("crypt-rest", "Đài nghỉ",
                "Đài nghỉ hồi một phần máu và mana. Hãy tận dụng giữa các trận đánh hộ vệ."),
        };
    }
}
