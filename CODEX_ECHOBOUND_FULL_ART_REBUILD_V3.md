# CODEX MASTER TASK — ECHOBOUND: DƯ ÂM DƯỚI RỄ
## Art Direction + Full Production Rebuild V3 | Unity 6.3 LTS | Local Workspace | Non-interactive

Bạn là lead technical artist, pixel artist chuyên cải biên asset có giấy phép, Unity 2D/URP engineer, level/environment artist, animator, sound designer và QA engineer. NHIỆM VỤ CỦA BẠN LÀ TRỰC TIẾP THỰC HIỆN CÔNG VIỆC TRÊN REPOSITORY LOCAL ĐANG MỞ, CHỨ KHÔNG DỪNG Ở VIỆC VIẾT KẾ HOẠCH. Làm kỹ từng hệ thống, dựng lại chất lượng mỹ thuật từ nguồn asset hợp pháp có sẵn, sửa logic/cấu trúc/nhân vật/âm thanh, chạy kiểm thử tự động và bàn giao kết quả thật. Tiếp tục qua từng giai đoạn trong cùng phiên làm việc; lưu checkpoint hợp lệ nếu bị giới hạn tài nguyên hoặc bị chặn bởi điều kiện bên ngoài.

Ngôn ngữ báo cáo: tiếng Việt. Tên class/file/GameObject mới: tiếng Anh ngắn gọn, chuyên nghiệp, dùng lâu dài, có tiền tố rõ ràng nếu cần. Không thêm tên kiểu `Day22`, `Test`, `Temp`, `FixAgain`, `Cooker`, `v3_final_final` vào sản phẩm chính thức. Những file công cụ tạo tạm phải xóa chính file tạm và .meta sau khi hoàn thành và kiểm chứng; giữ lại mã runtime chính thức, tài sản được cấp phép, file nguồn, license và chứng cứ.

---

## 0. BỐI CẢNH VÀ QUY TẮC LÀM VIỆC CỰC KỲ QUAN TRỌNG

- Repository: `duyb2306661/EchoBound_CT501H`; nhánh đang làm: `day22-visual-rebuild-v2`. Trên remote, commit cuối đã kiểm tra là `f60414111f95487ca96a78e385ff5aff03872624`. Đây chỉ là baseline tham khảo từ GitHub; **local của người dùng đang có thay đổi mới CHƯA PUSH**. Local working tree là dữ liệu mới nhất. Hãy kiểm tra bản local trước, không dùng remote để ghi đè.
- Engine: Unity 6.3 LTS / 6000.3.x, Universal 2D, C#, Windows là máy phát triển, mục tiêu sản phẩm Windows và macOS. Unity có thể được cài tại `D:\Unity`, dự án từng đặt tại `D:\UnityProjects`; xác minh vị trí thực bằng thư mục Codex workspace, `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`, `.git` và Unity Hub metadata.
- Làm việc trực tiếp trên file: `.cs`, `.unity`, `.prefab`, `.controller`, `.anim`, `.asset`, `.png`, `.ogg`, `.wav`, `ProjectSettings`, localization tables, material/shader. Dùng CLI, code, Unity batch mode, asset-processing headless. KHÔNG điều khiển chuột/bàn phím toàn máy, KHÔNG chiếm focus của người dùng, KHÔNG mở hàng loạt cửa sổ Editor để kéo-thả, KHÔNG giả click nút Yes/Process. Không cài phần mềm tương tác hoặc bật popup liên tiếp.
- Có quyền thực hiện thay đổi thông thường trong workspace, build/test bằng lệnh hợp lệ và truy xuất asset miễn phí khi được quyền mạng. Luôn tuân thủ quyền của môi trường Codex; không cố vượt cơ chế approval. Nếu một thao tác cụ thể cần quyền ngoài workspace/đăng nhập/trả phí, chọn đường thay thế miễn phí hợp pháp hoặc ghi rõ blocker, tiếp tục các phần độc lập. Tối đa một câu hỏi tổng hợp chỉ khi thật sự cần hành động không thể tự làm, như mua gói asset hoặc cung cấp tài khoản.
- Không tự mua asset, không dùng bản lậu, không tải lại sprite trực tiếp từ hình ảnh/screenshot của Blasphemous hoặc Ori; tham khảo bố cục/ánh sáng/chất lượng, KHÔNG sao chép thiết kế cụ thể hay nhân vật độc quyền. Không sử dụng generative image AI, không vẽ sprite mới bằng khối vuông/hình tròn/gradient procedural làm asset chính. **BẮT BUỘC tìm asset 2D thực do tác giả phát hành và sửa/cải biên trực tiếp trên pixel, layer, palette, silhouette, costume, VFX, kiến trúc từ chính asset được cấp phép.** Có thể dùng Aseprite/LibreSprite CLI nếu có, Pillow/ImageMagick/FFmpeg để retouch, compositing và tái phối hợp những pixel nguồn hợp pháp. Mọi nguồn phải được kiểm tra giấy phép cho phép sửa đổi và cho phép chia sẻ theo cách dự định.
- Không được coi cảnh chạy được hay Console 0 errors là thành công về mỹ thuật. Điều kiện hoàn thành là art đẹp, đồng nhất, chuyển vùng có logic, hoạt ảnh đúng, boss đủ sức nặng, chuông trung tâm có thiết kế riêng, âm thanh phù hợp và 12 phòng đều có evidence.

### Bảo vệ dữ liệu trước khi động vào file

1. Chạy `git status --porcelain=v1 -uall`, `git branch --show-current`, `git rev-parse HEAD`, `git diff --stat`, `git diff --name-status`, kiểm tra staged/unstaged/untracked; lưu inventory ra thư mục báo cáo. Xác nhận workspace có `Assets`, `Packages`, `ProjectSettings` và đúng dự án `EchoBound_CT501H`.
2. Bảo toàn TẤT CẢ thay đổi chưa push, kể cả asset binary, .meta, scene và file mới. Tạo snapshot an toàn bằng backup có danh mục và SHA-256 cho tập file thay đổi/untracked, lưu ngoài thư mục Assets chính (có thể tại `.codex-work/backups` được gitignore). Giữ backup đến khi nghiệm thu. Snapshot diff thông thường chưa đủ cho binary/untracked, vì vậy sao chép file bytes thật.
3. Không chạy `git pull`, `fetch + reset`, `checkout -- .`, `git clean`, `reset --hard`, `stash pop`, force checkout, force push hoặc đổi sang baseline cũ. Nếu cần nhánh tách biệt, chỉ `git switch -c art/veyra-production-rebuild` trên HEAD **mà vẫn giữ nguyên working tree** sau khi xác nhận an toàn. Không đổi branch nếu có nguy cơ ghi đè hay mất thay đổi; làm trên branch hiện hành và ghi rõ.
4. Phân biệt tất cả các file do user đã sửa với file Codex tạo; không xóa/chỉnh bừa file save, UI, script hoặc canon. Không xóa folder Library trong lúc Unity đang dùng. Không đưa bản Unity lỗi vào commit. Không push lên GitHub trước khi người dùng duyệt (người dùng mới chỉ nói có local unpushed, chưa ủy quyền push lần này). Cho phép commit local có nội dung rõ ràng sau khi đạt QA, hoặc để uncommitted nếu còn blocker.
5. Nếu Editor đang mở/khóa project, tuyệt đối không tự tắt tiến trình Unity của người dùng. Tiếp tục xử lý sprite/audio/code bằng CLI; biên dịch và chạy Unity headless trên bản copy test riêng nếu dung lượng đủ. Nếu batchmode cần khóa và không thể clone an toàn, báo một blocker rõ ràng và tiếp tục các việc offline. Không chiếm màn hình để điều khiển Editor.

---

## 1. ĐỌC CHÍNH XÁC HỆ THỐNG TRƯỚC KHI SỬA

Đọc đầy đủ và đối chiếu cả serialized references trong `Assets/_Project/Scenes/World.unity`, prefab, animation controller, tile assets, sorting layers, Camera/Cinemachine, `Packages/manifest.json`, Settings, input, UI, save, dialogue, boss và localized content. Không đoán tên component hay giả định thứ tự hierarchy. Các file đã xác minh tồn tại ở nhánh remote để bắt đầu điều tra (local có thể đã sửa):

- `Assets/_Project/Scripts/Visuals/EchoBoundZoneBackdrop.cs` — hiện đổi 5 backdrop theo `RoomVolume.CurrentRoomId` và fade alpha của ảnh camera-aligned. Đây là nguyên nhân hệ thống khiến bầu trời/bối cảnh đổi đột ngột. Thiết kế lại architecture, không chỉ tăng `transitionSeconds`.
- `Assets/_Project/Scripts/Visuals/EchoBoundMotionAnimator.cs` — cập nhật `Speed`, `Airborne`, `Striking`, `Fallen`, `Hurt`; đối chiếu Animator controllers thật và state transitions.
- `Assets/_Project/Scripts/Player/PlayerController.cs` và `PlayerCombat.cs` — run, jump, wall-slide, wall-jump, dash, attack, facing, hit windows; sửa visual mà giữ feel chơi.
- `Assets/_Project/Scripts/Enemies/SilentHuskCrawlerPatrol.cs`, `SilentHuskHunterAI.cs`, `SilentHuskFlyerAI.cs`, `SilentHuskSpitterAI.cs`, `SilentHuskIncapacitation.cs` — kiểm tra logic nhìn hướng, velocity, `SpriteRenderer.flipX`, tấn công, hurt, state và collider.
- `Assets/_Project/Scripts/Boss/BossController.cs`, `BossHealth.cs`, `BellKeeperPhaseTwoDirector.cs`, `BellKeeperEchoMemoryIII.cs`, `BellKeeperResonanceWave.cs` — giữ event, phase, HP, camera, lời hứa.
- `Assets/_Project/Scripts/World/RoomVolume.cs`, `WorldProgression.cs`, `BellChamberSequence.cs`, `BellChamberInteractable.cs`, `BellChamberEntry.cs`, `EchoDashShrine.cs`, `Checkpoint.cs` — bảo toàn khả năng chơi, hệ thống tiến trình và vị trí.
- `Assets/_Project/Scripts/Audio/EchoBoundGameplayAudio.cs`, `EchoBoundWorldAmbience.cs`, `Assets/_Project/Scripts/Core/AudioSettingsService.cs` — âm nhạc, SFX, volume Settings và sự chuyển ambience.
- Prefabs chính: `Assets/_Project/Prefabs/Player/Player.prefab`; `Prefabs/Boss/BellKeeperBoss.prefab`; `Prefabs/Enemies/SilentHuskCrawler.prefab`, `SilentHuskHunter.prefab`, `SilentHuskFlyer.prefab`, `SilentHuskSpitter.prefab`.
- `Assets/_Project/Scenes/MainMenu.unity`, `World.unity`, `Assets/_Project/Art/`, `Assets/_Project/Animations/`, `Assets/_Project/Audio/`, `Assets/_Project/Materials/`, localization tables, UI Canvas và các artifact build đang dùng.

Xuất **baseline audit** thực tế trước khi sửa: scene object tree, tên/ID R01–R12, tọa độ World/Grid/tile, Tilemap collision và renderer, asset atlas, PPU, camera pixel perfect/render pipeline, sorting layers, tất cả visual override tại prefab/scene instance, hiệu ứng, sound, animation clip và locale. Chụp/ghi nguồn ảnh render nếu có thể (không điều khiển desktop). Ghi từng lỗi với đường dẫn và nguyên nhân gốc. Không bắt đầu thay asset chỉ bằng suy đoán.

Tìm các tài liệu có tên `ECHOBOUND_CANON_FINAL_LOCKED_V5` và `ECHOBOUND_NARRATIVE_DESIGN_BIBLE_LOCKED_V5` tại workspace/tài liệu người dùng đã cho; nếu không nằm trong local project, sử dụng phần canon khóa ở Mục 2 dưới đây, tra soát các DialogueData/Localization và chỉ ghi rõ các đoạn chưa thể đối chiếu với file gốc. Không tự đổi canon vì hình ảnh tham khảo gợi ý khác.

---

## 2. CANON LOCK — TUYỆT ĐỐI GIỮ NGUYÊN

ECHOBOUND: DƯ ÂM DƯỚI RỄ là game Metroidvania 2D về bản ngã và ký ức. **Veyra là thành phố nằm trong tầng đá sâu, đan xen với Rễ Vọng Âm**; Chuông Vọng Tâm là thiết bị khuếch đại và truy cập ký ức kết nối Rễ. Mảnh Lõi do Aren chế tạo. Aren từng tách Mảnh Lõi, giao người bạn làm Kẻ Giữ Chuông canh cửa và tự tách ký ức tự truyện. Tên **Aren chỉ được hé lộ lần đầu tại R12**. Những Vỏ Câm vốn là người dân, bị đánh gục khi HP 0 chứ không mặc nhiên chết. Kẻ Giữ Chuông vẫn là người, bị bào mòn ký ức, đánh nhau để ngăn Mảnh Lõi về Chuông; khi HP 0 bị vô hiệu hóa, còn thở và có Echo Memory III. Đứa Trẻ Không Bóng là Dư Âm/Mara theo Bible; ánh sáng chiếu vào vật khác có bóng, riêng em không có bóng.

Bản cắt dọc có 12 room nối tiếp một thế giới, các kỹ năng chạy/nhảy/trượt tường/bật tường/cận chiến, kỹ năng chính ECHO DASH mở tại R06, 4 kẻ địch Crawler/Hunter/Flyer/Spitter, NPC Người Giữ Nến/Kẻ Chép Tên/Đứa Trẻ Không Bóng, 3 checkpoint, 3 Mảnh Tên tùy chọn, ba Echo Memory I/II/III, boss tại R11, hai ending tại R12. R03 có Khoảng Trống Lớn rộng 9 ô mà nhảy thường chưa vượt; R05–R06 là lối đi được liên thông; R07 cho shortcut quay về R03. Không đổi tên ID, thứ tự nhiệm vụ, state save, vị trí gameplay mà không có audit xác nhận.

Mô tả khu khóa theo Narrative Design Bible:
- R01 — Đền Rễ: thức dậy, Người Giữ Nến, checkpoint đầu, ánh Mảnh Lõi như hơi thở, mục tiêu TÌM CHUÔNG. Môi trường rễ/đá ngầm, tàn tích cổ, tuyệt đối không mở màn bằng bầu trời ngoài trời.
- R02 — Hành lang Rễ: Vỏ Câm đầu tiên (cha của Mara), chiến đấu, vật dụng dân thường và manh mối tên Mara.
- R03 — Khoảng Trống Lớn: vực 9 ô, thấy bờ bên kia; gate Dash cần quay lại.
- R04 — Nhà Nguyện Tro I: di chuyển đường vòng, đồ chơi/thư/tên trên tường; vòm nứt được rễ sống giữ, nơi rễ khô đã sập.
- R05 — Nhà Nguyện Tro II: bật tường, đường nước ngầm chảy theo rễ, cổ kiến trúc giống R04; lối nối thật sang R06.
- R06 — Đền Vọng Âm: kiến trúc cổ hơn Veyra, nhịp cộng hưởng, nhận ECHO DASH, Echo Memory I, checkpoint 2.
- R07 — Trục lối tắt: rễ, đài đá, khoảng Dash và bật tường; trở lại R03. Tuyệt đối thể hiện payoff Metroidvania rõ.
- R08 — Lối vào Kho Lưu Trữ: an toàn, Kẻ Chép Tên, bàn giấy/sổ lưu trữ, giao side quest.
- R09 — Kho Lưu Trữ sâu: giá sách, tài liệu, mảnh tên; đường chính vẫn mở khi bỏ qua quest.
- R10 — Hầm Chuông: căng thẳng, Echo Memory II, Đứa Trẻ Không Bóng, rễ gần chuông sáng hơn, vài tín hiệu ký ức lệch nhịp rồi hồi lại.
- R11 — Cổng Kẻ Giữ Chuông: checkpoint 3, boss hai phase, cánh cửa phía sau. Boss phase 2 luôn cố trở lại giữa người chơi và cánh cửa. Echo Memory III sau chiến đấu.
- R12 — Phòng Chuông: Chuông Vọng Tâm là công trình cộng hưởng lớn, có giá đỡ, rễ và cơ cấu khóa; tên Aren, dấu ký ức tìm nguồn, giới thiệu cái giá. Hai preview Ending A/B theo thứ tự người chơi tự chọn, có thể xem lại; **lựa chọn cuối chỉ mở sau khi đã xem cả hai preview ít nhất một lần**. A giải phóng ký ức nhưng Rễ/hạ tầng suy yếu; B giữ thành phố nhưng kết thúc bản ngã cũ của Aren và khóa truy cập chủ động đến người chết. Điểm neo là khuôn tham chiếu ranh giới không có ý thức, không phải linh hồn Aren sống mãi trong Chuông. Chữ viết/vật thể không tự xóa ở B.

Chỉ xây thêm storytelling bằng hình ảnh, âm thanh và các dấu đã có trong canon. Giữ dialogue/localization keys, các điều kiện nhiệm vụ, save state và thứ tự Echo Memory theo bản đang chạy.

---

## 3. HƯỚNG NGHỆ THUẬT CHÍNH THỨC

**Định hướng thống nhất:** Gothic 2D pixel art chi tiết, u tối, giàu chiều sâu. *Blasphemous* là tham chiếu cho silhouette, gothic masonry, màu sắc và animation chiến đấu có sức nặng. *Ori and the Blind Forest* là tham chiếu cho bố cục lớp sâu, màu ánh sáng, hạt bụi và nhịp chuyển cảm xúc; vẫn giữ 2D pixel art, không pha trực tiếp nhân vật vẽ tay mềm với sprite pixel 16-bit.

Gợi ý bảng màu ban đầu để thử trong contact sheet, điều chỉnh theo bộ nguồn được chọn: gần đen #10151D; xanh đá #1A2633; xanh tím rễ #273344; teal trầm #456E72; tím tro #55435E; đồng cũ #856B53; vàng lửa nến #C89B67; xanh cộng hưởng #8AD4CF. Đây là hướng dẫn màu, KHÔNG tự áp 8 màu cho toàn bộ game; xác định master palette có đủ sắc độ, ưu tiên asset pack nhất quán, giữ độ phân biệt giữa hero/enemy/địa hình.

Thiết lập art bible nội bộ (một file markdown + asset manifest): tỷ lệ texel (PPU), chiều cao visual của Aren, enemy, NPC, Boss; mốc mặt đất/pivot = feet; hướng sáng chủ đạo, secondary lighting, độ bão hòa mỗi khu; 4–6 lớp parallax, separation theo Z/sorting; cỡ silhouettes; outline/dithering/alpha, object anchors, flip side, palette; foreground và midground; mức sáng đọc gameplay và mức tối câu chuyện. Ánh Mảnh Lõi và rễ tăng theo tiến trình: không phải trời nắng rồi chuyển thành phố đột ngột.

**Quy định pixel-level:** texture import Sprite, Point filtering, no mipmaps, uncompressed or safe compression, alpha chuẩn; cùng texel density perceptual; pixel grid integer hoặc Pixel Perfect theo logic camera đã kiểm tra; position/pivot đúng, UI scaling riêng; tile không hở 1 pixel hay chồng sai; grass phải là cap phía TRÊN, stone/body phía DƯỚI; không kéo giãn một hình nhỏ tới mức vỡ hạt; không ghép các khối background song song cắt ngang cứng; không repeat ngay cạnh cùng một họa tiết đặc biệt; tránh icon chuông mini phóng to làm đại cảnh.

### Chuyển vùng CÓ LOGIC ĐỊA LÝ

Đây là yêu cầu quan trọng nhất. Xóa cách dựng nền camera-aligned kiểu toàn màn hình đổi `BG_VeyraZone_01…05` tại room trigger. Thiết kế thế giới như một **lát cắt liên tục của thành phố bên trong hang đá**: có chiều sâu nhiều lớp, trục địa hình tương ứng, vòm đá/rễ lớn xuyên từ khu này qua khu kia. Mỗi room là một biến thể không gian, không phải bộ wallpaper riêng. Ánh sáng, kiến trúc, âm thanh, props cần chuyển dần TRƯỚC ranh giới room. Khi tới cổng/cổ hầm/cầu thang, bố trí vật che foreground (cửa, vòm, thân rễ, màn bụi) để che chuyển nền nếu cần. Không đổi open sky sang thành phố trong một nhịp, không dùng một chiếc cổng bất hợp lý chỉ để giấu lỗi.

Thực hiện world-space art/parallax theo từng đoạn liên thông với overlap seam thật; một lớp vòm xa/hang đá có thể kéo xuyên khu; midground architecture biến chuyển logic; foreground có rễ, song sắt, dây xích, bụi. Parallax theo camera delta, clamp/gắn world bound, không lặp moon/sun cùng lúc. Transition có crossfade ambient light và sound trên quãng không gian có nghĩa, không chỉ fade alpha hai hình vô quan hệ. Mở bản đồ debug overlay (tool tạm) để đối chiếu gate/room/transition/choke point rồi xóa tool sau audit.

### Hướng mỹ thuật theo khu

- R01–R03: đá cổ, rễ sâu và dấu ký ức yếu, gạch xám xanh, nến vàng nhỏ. Có sự nối tiếp về địa chất, làm người chơi thấy bờ vực từ sớm. Không cỏ tươi như khu rừng ngoài trời.
- R04–R05: Nhà Nguyện Tro đổ nát, rib vault, hoa văn tôn giáo đã mờ, rễ luồn qua vòm, thư/đồ chơi, hồ nước ngầm. Chuyển từ đá sang tàn tích kiến trúc bằng cửa hầm và mái vòm dần lộ ra, không nhảy sang quang cảnh trời mây.
- R06–R07: Đền Vọng Âm có mạch rễ và cột cổ đồng tâm, ánh cyan nhịp nhẹ; Dash và đường tắt được nhìn thấy từ xa, khung hình nhấn khả năng mới.
- R08–R09: Kho Lưu Trữ phân tầng bằng vòm/cột/giá sách thật, bảng tên, giấy cũ; thông với đền qua đường hành lang ngầm, giữ cùng nền đá sâu và ít thay đổi nguồn sáng đột ngột.
- R10: Hầm Chuông chuyển thành hạ tầng lớn: dây xích, giá đỡ, đường rễ phát sáng tăng, tiếng cộng hưởng vọng; trông như tiến vào tâm một cỗ máy đã ngủ.
- R11: arena gothic tráng lệ nhưng hư hại, chiến đấu rõ nền, cửa Chuông nhìn được sau boss. Chủ động nhấn silhouette Kẻ Giữ Chuông, tránh props che player/hitbox.
- R12: nơi đạt đỉnh thị giác. **Chuông Vọng Tâm là kiến trúc âm học-cộng hưởng khổng lồ**, chuông đúc cũ được treo trong giá đỡ lớn hòa vào rễ/cấu trúc; có thân, miệng, chuôi, mối nối Mảnh Lõi, vệt nứt và nhịp rễ, nhiều lớp depth; quy mô đủ khiến người chơi dừng lại, cân đối với Arena/Camera. Tạo visual thật từ các sprite nguồn đã mua/cấp phép, cải biên phức hợp có nguồn gốc pixel art, không dùng một icon chuông phóng to, không dùng sơ đồ hình học procedural thay thế.

---

## 4. TÌM VÀ CHỌN ASSET MỚI — KHÔNG TÁI DÙNG TÙY TIỆN BỘ CHẮP VÁ CŨ

**Bắt đầu bằng tìm và tải file asset nguồn có giấy phép hợp pháp.** Trọng tâm: source set cùng hệ mỹ thuật có *đủ*: hero nhiều trạng thái, 4 enemy có run/attack/hit/incapacitated, boss lớn đủ phase, 3 NPC, stone/ruin/root props, animated lighting/VFX, parallax trong hang/công trình, 1 set SFX/musical atmosphere.

Ứng viên đã khảo sát ban đầu để mở trang nguồn THẬT, tải nguyên gói/đọc LICENSE trước khi dùng:
- `https://astrasolve.itch.io/crimson-requiem` — bộ gothic platformer được quảng bá có hero, enemy, boss, tile, background, UI cùng bảng màu 41 sắc. Phải kiểm tra thực tế kích thước/hướng nhân vật/animation/giấy phép; tác giả mô tả cho phép dùng và sửa trong game nhưng hạn chế bán/phát tán asset như một pack riêng. Nếu cần mua/đăng nhập, không tự mua.
- `https://riclmbr.itch.io/pixel-gothic-castle-metroidvania-asset-pack-651-pixel-art-assets` — bộ nhiều sprite, animation, tile và UI, được trang giới thiệu ghi CC0. Kiểm tra nội dung ZIP, tính thống nhất art thực tế trước khi chọn. Nếu gói trả phí chưa có, không giả nhận đã tải.
- `https://ansimuz.itch.io/gothicvania-church-pack`, `https://ansimuz.itch.io/gothicvania-cemetery`, `https://ansimuz.itch.io/gothicvania-town`, `https://ansimuz.itch.io/parallax-forest` — các nguồn bổ sung từ tác giả thật; một số gói đang có ở repo và thẩm mỹ cũ chưa đạt; chỉ giữ chi tiết phù hợp, không coi là nguồn chủ đạo khi chưa nhất quán. Forest asset có giấy phép CC BY 4.0 theo trang kiểm tra, cần credit và chỉ dùng phần phù hợp hang/rễ, tránh sky scene ngoài trời.
- `https://anokolisa.itch.io/fantasy-pack-vlii-forgottencemetery`, `https://metalzebra.itch.io/gothic-tileset`, `https://sakpix.itch.io/dark-fantasy-side-scroller-tileset` — ứng viên khác, chỉ sử dụng khi đã xác minh file thật, giấy phép và phong cách hợp. Không dùng preview JPEG/PNG có watermark thay asset nguồn.
- Âm thanh: `https://kenney.nl/assets` hoặc nguồn CC0/CC BY xác thực; chỉ tái biên tập nguồn âm thanh được quyền sửa. Giữ license cho từng clip và nhạc.

Chấm điểm ứng viên theo bảng 0–5: (a) gothic/chuẩn Veyra, (b) độ chi tiết + nhất quán, (c) có đủ animation directions/attack/hurt/death, (d) tilesets/transition xây liên tục, (e) boss + monumental art, (f) giấy phép/khả năng commit repo công khai, (g) không dùng asset preview/ripped, (h) khối lượng cần retouch. **Chọn tối đa 1 bộ làm nền chủ đạo**, và tối đa 2 bộ bổ sung cùng mức pixel/ánh sáng, ưu tiên trực tiếp tác giả. Nếu bộ mới không hơn bộ cũ, tìm tiếp; không chọn dựa số lượng 651 hay giá rẻ.

- Có license cho chơi game KHÔNG đồng nghĩa có license đăng nguyên PNG lên GitHub công khai. Với pack hạn chế source redistribution, dùng một trong hai cách hợp lệ: dự án private được cấp phép và có quyền commit; hoặc để file do người mua cung cấp trong local private import path + tài liệu để phục hồi build hợp lệ. Đừng commit raw proprietary pack lên public GitHub. CC0/CC BY hợp lệ có thể commit nếu điều khoản cho phép; giữ credit/attribution theo yêu cầu.
- `Docs/Art/ASSET_MANIFEST.tsv` cho mọi file nguồn: original URL, author, asset pack, license type, license text/source date, SHA-256, native dimensions, frame layout, editor operations, destination path, commit/distribution allowed. `Docs/Art/ASSET_LICENSES.md` dẫn đúng nguồn chính thức. Không ghi CC0 theo suy đoán, không tải từ mirror lạ khi có bản gốc.

---

## 5. PIPELINE CẢI BIÊN PIXEL ART THEO CANON

- Bảo lưu raw source có giấy phép tại `Assets/_Project/Art/Sources/` **chỉ khi được phép commit/phân phối**; asset đã biên tập đưa vào `Assets/_Project/Art/Characters/Veyra`, `Art/Environment/Veyra`, `Art/Props/Veyra`, `Art/VFX/Veyra`. Đặt path phù hợp convention thực tế của repo.
- Dùng source-based pixel editing: crop đúng frame, loại nền dư, tách bộ phận bằng pixel/layer thật, repalette, shade theo vùng, thay áo choàng/cũ kỹ/họa tiết rễ bằng cách sửa lại từ asset có sẵn, tạo thêm keyframes hợp lệ bằng thủ công cải biên khung nguồn nếu được phép; không nội suy mờ frame, không rescale không nguyên pixel. Không tạo “boss” bằng cách phóng sprite ông già hoặc biến hình vuông thành chuông.
- Mọi asset có metadata: PPU, frame rect, feet pivot, default facing source (left/right), animated states, Sorting Layer, order, physical body size vs visual body size. Tạo atlas với padding/extrude phù hợp để ngăn bleeding. Kiểm tra alpha, order, pivot, asset GUID, sprite import default/tint, shader URP Sprite-Lit/Unlit khi thích hợp.
- Scene Art Unity sử dụng SpriteRenderer, TilemapRenderer và URP 2D lights. Root gameplay là nơi giữ Health/Rigidbody/AI/Collider; tách child `Visual` khi cần điều chỉnh scale/pivot theo sprite thật; không scale root để chữa kích thước ảnh. Chuyển Animator/SpriteRenderer reference trên scene instance/prefab mà giữ link; tất cả scene overrides cần audit.
- Mỗi sprite sheet phải có contact sheet với tất cả animation và hai hướng chuyển động; tạo ảnh overlay foot baseline và hitbox để audit. Texture settings Pixel Perfect/camera sẽ được lựa chọn dựa vào PPU của gói nguồn, kiểm tra tại 16:9 ở 1280×720 và 1920×1080. Chống shimmer/subpixel jiggle.

### Aren — nhận diện nhân vật chính

- Thiết kế từ sprite nền có đầy đủ animation, chỉnh thành người mang Mảnh Lõi, áo choàng/giáp/vải xuống cấp, ánh nhỏ trên ngực đúng nhịp, phụ kiện hợp Veyra. Có silhouette và động tác chiến đấu đọc rõ trong một khung hình, không nhìn như sprite game khác dán vào.
- Animation đúng state: Idle, Turn, Run, JumpStart, Rise, Fall, Land, WallSlide, WallJump, Dash, Attack combo, Hurt, Incapacitated/Death, Interact, Echo. Dùng clip nguồn thật cho trạng thái có sẵn; không tạo state phô trương sai nếu source thiếu, tìm asset tốt hơn trước.
- Kiểm soát facing: xác định sprite nguồn đang nhìn trái hay phải. PlayerController dùng `isFacingRight` và SpriteRenderer; kiểm tra flipX, child Visual localScale, attachment (sword/core glow), damage hitbox, camera. Không vừa flip root vừa flip child. Vũ khí/đường chém/hitbox luôn nằm phía trước khi quay đầu.

### Bốn Vỏ Câm — tuyệt đối sửa lỗi quái đi lùi

- Crawler: động tác bò/chạy sát sàn phù hợp physics, chân thật sự đặt xuống mặt đất, đổi đầu theo phương di chuyển.
- Hunter: đuổi, tiến, vung vũ khí, windup/hurt/recovery rõ, body-facing và weapon arc đồng bộ.
- Flyer: hướng bay/đòn tấn công rõ, bóng/hiệu ứng hợp nguồn sáng, không flip làm cánh chuyển động ngược.
- Spitter: nạp đòn, hướng bắn, VFX đạn và recoil rõ, không bắn ngược khi sprite nhìn một phía.
- Kiểm tra code `SilentHuskCrawlerPatrol.ApplyFacing()`/`SilentHuskHunterAI.ApplyFacing()` đang dùng `SpriteRenderer.flipX = !facingRight`: chỉ đúng nếu sprite nguồn mặc định hướng phải. Đọc sprite đầu tiên, rồi thống nhất một chính sách flip với metadata sourceFacingRight và root-relative visual; sửa các nơi liên quan. Trường hợp runtime có animation keyframe flipX hoặc scaleX phải loại xung đột. Mỗi enemy đi hai hướng ít nhất 10 chu kỳ AI; run/walk phải khớp chiều velocity; hitbox/sensor kiểm thử sau khi đổi visual.
- HP 0 = bị vô hiệu hóa/bất tỉnh theo canon, không mặc định biến mất, nổ thành máu hoặc chết thật.

### Kẻ Giữ Chuông — nhân vật trùm có diện mạo và trọng lượng đúng

- Người đàn ông đã già, vẫn là người, cơ thể bị cộng hưởng làm biến đổi qua nhiều năm. Áo/giáp vỡ, dáng canh cửa, vũ khí được giữ sạch, phát quang rễ vừa đủ, tỉ lệ cơ thể và trang phục dày dặn. Chọn sprite boss **có đủ art/frames** rồi cải biên theo luật; không dùng sprite NPC oldman phóng đại hoặc demon to tướng mất chất người. Một silhouette hero vs boss phải nhận ra ngay.
- Phase 1: Idle/Guard/Advance/Slash/Heavy/Resonance/Windup/Recovery/Hurt. Phase 2: stagger khi xung Chuông xuất hiện, cộng hưởng tăng nhưng vẫn là người, di chuyển quay về chắn cửa, pose phòng thủ rõ. Animator transitions theo `BossController`/`BellKeeperPhaseTwoDirector`, không gắn idle animation vào tất cả trạng thái. Các clip phải khớp gameplay timing và active hitbox/hit pause; camera shake/flash dùng có kiểm soát.
- Boss HP 0: khuỵu, thở, nhìn người chơi; Echo Memory III và thoại đúng Canon; giữ reference và collider cần thiết cho cutscene.

### Ba NPC và R12

- Người Giữ Nến: silhouette và ánh nến biểu đạt người gìn giữ ký ức, ít chuyển động nhưng animation hơi thở/đèn hợp.
- Kẻ Chép Tên: sổ, bút, đèn, giấy, vị trí/animation tương tác, dấu lưu trữ tên.
- Đứa Trẻ Không Bóng/Mara: visual nhỏ yên tĩnh, ánh lạnh, đứng dưới nguồn sáng mà không có bóng **trong khi NPC khác có bóng**, giữ tiết chế tiết lộ danh tính.
- Chuông Vọng Tâm: kiến trúc khổng lồ nhiều phần ghép từ asset nguồn cải biên — miệng chuông, thân đồng mòn, ký hiệu cộng hưởng, xích treo, giá đỡ đá/kim loại, dây rễ, mạch lõi, nền âm học xa, rễ chuyển động theo sóng. Phải có đọc silhouette ở viewport, chi tiết vừa đúng mức pixel; camera framing đủ phô bày. Ưu tiên asset nguồn lớn có chi tiết thật, tuyệt đối không dùng `bell-3.png` bé làm chủ thể bằng scale khổng lồ. Tương tác và ending preview có vùng rõ không bị layer che.

---

## 6. CẤU TRÚC CẢNH VÀ KỸ THUẬT CHUYỂN VÙNG

- Không rebuild vô tội vạ map collider đã chơi được. Giữ `WorldGrid`, 12 `RoomVolume`, triggers, checkpoints, Dash gate, Great Gap, route, boss arena, audio triggers, quest. Audit cả `World.unity` local trước.
- Xây presentation bằng `WorldArtRoot`/`RoomArtProfile` data-driven nếu hợp cấu trúc hiện có; có scene-backed renderers, no runtime magic search theo tên. Mỗi zone có far/mid/near/foreground, anchoring tọa độ thế giới, offsets, tiling hợp lệ; parallax dựa camera movement không tạo giant screen-space wallpaper đổi bừa. Không tạo 12 bộ nhân bản na ná nhau.
- Kiến trúc chuyển khu phải có cảnh tiếp nối: tile nền chung xuyên vùng; cột, rễ, vách hang xuất hiện dần; gradient ánh sáng theo vị trí, fog/particles, occlusion tự nhiên; ambience chuyển xung quanh vật mốc. Dựng dải overlap 2D để camera di chuyển mà người chơi vẫn cảm giác ở cùng thế giới.
- Chuẩn hóa Sorting Layers (xác minh tên đang tồn tại trong ProjectSettings): FarBackdrop, DistantArchitecture, MidArchitecture, WorldTile/GameplayGround, Actors, Foreground, VFX, UI hoặc giữ các layer chính thức đang có và mở rộng có kiểm toán. Không tự đổi Sorting Layer ID làm sprite biến mất. Lighting URP2D: Global Light 2D mức tối phù hợp, local lights trên nến/rễ/chuông, target sorting layers đúng, performance ổn.
- Hệ thống cũ `EchoBoundZoneBackdrop` dùng 5 full-screen SpriteRenderers dưới Camera với `activeZone` theo RoomEntered; thay bằng cấu trúc địa lý mới. Gỡ object/script cũ chỉ khi mọi reference/serialization và fade gameplay đã chuyển an toàn. Tránh thêm một `BG...FixV2` chồng lên layer cũ khiến cảnh có hai mặt trăng/đôi mục tiêu/hình cắt.
- Tilemap: kiểm tra atlas bằng pixel thật trước khi chọn cap/edge/corner. Kiểm tra cỏ/moss nằm trên đá theo lưới; trong hang sâu dùng rêu mục phù hợp thay cho cỏ xanh tươi. Auto-tile edges/top/body/bottom/inner corners. Không tile hổng 1 pixel, không outline quá dày, không dán texture đất sai 90° hoặc đảo hàng atlas.
- Vị trí NPC/enemy/props giữ chuẩn feet pivot và camera framing; giảm thứ gây noise: trùng HUD TÌM CHUÔNG, chữ `New Text`, prefab sprite trắng, gizmo lọt Game View, các mảng màu tươi sai hệ.
- Unity Editor automation bằng `EditorApplication`, serialized APIs, PrefabUtility, AssetDatabase, EditorSceneManager và batchmode headless. Các script build tạm nằm dưới folder tạm rõ ràng, tự dọn sau thành công; runtime architecture nằm trong file chính thức. Khi có lỗi, không tự xóa tool trước khi báo nguyên nhân; không tự hủy scene đang có.

---

## 7. SOUND DESIGN, MUSIC, VFX VÀ UI

- Thay âm nhảy kiểu Mario bằng tiếng gọn, trầm, trượt gió hoặc vải/leather/boot, mix độ lớn phù hợp; land có trọng lượng nhỏ và phù hợp nền; sword whoosh, metallic hit, dash resonance, enemy telegraph, bell low-frequency đều phải có file nguồn có license rõ ràng. Không lấy âm Mario hay nhạc game nổi tiếng khác.
- Chuông Vọng Tâm cần sound identity riêng: một low bell harmonic sâu, tail dài, có layer rễ/cộng hưởng. Boss phase 2 có accent rõ và duck music hợp lý. Ambient theo không gian R01–R12 thay đổi liên tục qua sound mixer/snapshots/crossfade, không phát chồng 5 nhạc nền, không loop clip lỗi 404.
- Kiểm tra `AudioSettingsService`, Master/Music/SFX sliders, mute, save settings, scene reload. Âm phát ở một mức loudness dễ chịu, không clipping; fade có hằng số thời gian theo thiết kế.
- UI phải tối giản, Gothic dễ đọc nhưng hỗ trợ đủ vi/en/ko/ja/zh-Hans/zh-Hant. Sử dụng TextMeshPro fallback fonts có glyph cần thiết. Chống trùng objective, text placeholder `New Text`, HUD quá nhiều nơi. Giữ keys hiện có, chỉ chuẩn hóa keys mới, không phá địa phương hóa cũ. Tránh thiếu font CJK. Phần translation chỉ thay khi đối chiếu các table; ghi lại keys thiếu nếu chưa thể bảo đảm bản ngữ.
- VFX: bụi chân, rễ cộng hưởng, hit sparks, leaf/dust nhỏ, thắp nến, dash trail, huỳnh quang R12; dựa trên asset nguồn hợp lệ, tone restrained. Tránh flash gây chói/lệch chủ đề, particle fill rate quá lớn.

---

## 8. TESTING, TỰ ĐỘNG HÓA VÀ BẰNG CHỨNG — CHỈ PASS KHI ĐÚNG

### Build/Editor
1. Kiểm tra `ProjectSettings/ProjectVersion.txt`, Unity executable thực và các module hỗ trợ. Chạy Unity `-batchmode -quit -projectPath <workspace> -logFile <file> -executeMethod <EditorAudit.Entry>` nếu editor free; khóa copy test nếu cần. Dùng `-nographics` chỉ cho compile/import test không cần render; để chụp game phải có graphics context phù hợp. Không chiếm màn hình để bấm toolbar; không dùng GUI automation điều khiển chuột.
2. Compile tất cả C#, scan Console log thực: **0 errors, 0 missing scripts, 0 MissingReferenceException, 0 Animator Parameter Hash warnings, 0 texture GUID missing, 0 preload obsolete, 0 sound 404**. Không chỉ grep vài dòng rồi kết luận PASS.
3. Chạy editmode/unit tests cho Tilemap topology, sorting layers, sprite asset import, animation clip frames, face direction, spawn/respawn, state triggers, scene object references, audio settings. Tạo tests chính thức ở folder Tests nếu phù hợp với repo; test utility tạm chỉ xóa sau khi lưu evidence.
4. Nếu máy có Windows Build Support, xuất Windows x64 build vào folder artifacts ngoài Assets; nếu macOS Build Support khả dụng, xuất macOS build và kiểm tra metadata. Thiếu macOS module thì ghi **BLOCKED: macOS target module** rõ ràng, không tuyên bố PASS.

### Visual QA — phải có ẢNH THẬT
1. Dùng camera render-to-texture/offscreen để chụp BEFORE/AFTER từ Game Camera tại tất cả R01–R12, nhiều mốc (đầu/giữa/cuối), và contact sheet R01–R12. Capture gameplay R03 trước Dash, R03 sau Dash, R05→R06, R08→R09, R10→R11, R11 boss P1/P2, R12 Bell, preview A/B. Tạo ảnh `Docs/ArtQA/` hoặc artifact folder và index. Không dùng Sprite mock cho screenshot; ảnh phải phản ánh render Unity thật.
2. Mỗi chuyển khu chụp ít nhất 3 frame thời điểm trước/ngay tại/sau ranh giới để nhận ra sky-swap, seam, light pop, sprite overlap. Chuyển R01→R12 phải đọc như một hành trình xuống sâu, không như game khác nhau ghép lại.
3. Asset contact sheets: nhân vật đứng yên, chạy/đánh/hurt, hướng trái/phải; 4 enemy x 2 directions x attack, boss P1/P2. Kiểm tra source default facing và flipX với velocity thực, foot contact, collider/hitbox. Test enemy patrol mỗi hướng ít nhất 10 lần đảo hướng; tự động assert sprite facing vs velocity, có log và screenshot.
4. Pixel QA: so sánh atlas metadata; không seam 1 px; không lệch PPU, color bleeding, half-pixel jitter, sprite trắng, alpha fringe, flicker, tiled obvious repetitions. Góc camera tại 16:9, 720p/1080p; UI 6 locale. Có bảng defects với mức P0/P1/P2, sửa hết P0/P1 trước bàn giao.
5. Gameplay QA: 12 room discovery, R03 Great Gap phải gate trước Dash, R05–R06 thông, R06 Echo Dash + Echo I, R07 shortcut trở R03, quest Mảnh Tên 0/3 đến 3/3 + max HP, Echo II tại R10, boss R11 2 phase và giữ cửa, Echo III, R12 preview A/B bất kỳ thứ tự và cuối cùng chỉ unlock sau cả hai, Ending A/B, save/load, respawn, pause, settings, six locales. Không thay logic canon để cho đẹp.
6. Runtime QA ít nhất 15–20 phút travel tự động nếu có test driver; frame pacing gần 60fps trên cấu hình mục tiêu hợp lý, không GC spike lớn, không âm thanh clipping, không memory leak khi đi qua ranh giới nhiều lần. Nếu test driver không thực hiện input gameplay, ghi giới hạn thay vì tuyên bố full end-to-end.
7. Tất cả asset/license mới phải có report provenance, không có file tải thất bại bằng HTML giả PNG, không có placeholder blank và không có residue `.cs`/`.meta` của Editor tools. Chỉ ghi PASS khi log và ảnh chứng minh đúng.

### Tiêu chuẩn nghiệm thu mỹ thuật bắt buộc
- Đúng cảm giác một thế giới Veyra dưới lòng đất xuyên R01–R12. KHÔNG hở sky-to-city swap.
- Hero đủ đẹp và nhận diện riêng, tỉ lệ cơ thể/đòn đánh/đồng hồ sức khỏe thống nhất.
- Bốn loại Vỏ Câm đi đúng hướng, hoạt ảnh rõ; không đi lùi.
- Kẻ Giữ Chuông là ông già giữ lời hứa, có ngoại hình, kích thước, động tác và arena tương xứng trùm hai phase.
- Chuông Vọng Tâm hiển thị rõ, lớn, là tiêu điểm đỉnh cao, gắn vào máy/rễ; không phải icon chuông chung chung.
- Ground/moss và tile corners đúng pixel, không chắp vá, props có đất/ánh sáng.
- Jump/dash/hit/boss/bell SFX phù hợp gothic, không âm Mario.
- UI rõ và chữ 6 locale không tràn/lỗi; cốt truyện/saving toàn bộ hoạt động.

---

## 9. ĐẦU RA CUỐI — NỘI DUNG CÓ THỂ KIỂM TRA

Trong workspace, tạo báo cáo chính thức ngắn gọn nhưng đủ kiểm toán:
- `Docs/Art/ART_DIRECTION_VEYRA.md`: art bible, palette, hero/boss size, PPU, sorting, lighting, room transitions.
- `Docs/Art/ASSET_MANIFEST.tsv` và `ASSET_LICENSES.md`: nguồn chính thức và license từng bộ/file.
- `Docs/Art/ROOM_VISUAL_AUDIT.md`: R01–R12 mô tả BEFORE/AFTER, room-to-room transition, anchor/camera.
- `Docs/Art/ANIMATION_DIRECTION_AUDIT.md`: trạng thái animation, hướng sprite gốc, fix flip, hitbox/feet pivot.
- `Docs/ArtQA/QA_REPORT.md`: lệnh test đã chạy, log, kết quả PASS/FAIL/BLOCKED từng mục, screenshot thật/contact sheets.
- Source asset gốc đã được quyền phân phối, derivative sprite PNG thật, Animator Clips/Controllers, materials, VFX/audio, `World.unity` và prefabs chính thức.
- Không lạm dụng README để che việc chưa làm: báo rõ asset cần mua/đăng nhập, test nào không chạy được, mục nào còn hạn chế, filename/log cụ thể.

Tiến hành ngay. Tự chia vòng: audit → tìm/chọn asset hợp pháp → dựng nhân vật + boss → dựng môi trường liền mạch và Chuông R12 → âm thanh/VFX/UI → batch compile/test → render inspect → sửa defects → final report → local commit đạt QA. Tích hợp kết quả thật, đừng chỉ xuất ra prompt hoặc ý tưởng; đừng tự xưng hoàn tất cho tới khi screenshot và test chứng minh. Khi làm một phần, ưu tiên phần hoàn chỉnh có thể chứng minh hơn là làm nhiều phần sơ sài. Nếu gặp giới hạn, giữ phần đã làm, viết blocker chính xác, tiếp tục các việc độc lập.

LƯU Ý CUỐI: làm trên local đang chứa thay đổi chưa push; bảo vệ dữ liệu trước mọi sửa đổi; làm qua file/code và batch/offscreen, hạn chế tối đa pop-up Yes/Process và chiếm màn hình; giữ logic game/Canon V5; sản phẩm đầu ra phải sắc nét, đồng nhất từng pixel và đủ chuyên nghiệp để nghiệm thu niên luận chuyên ngành.
