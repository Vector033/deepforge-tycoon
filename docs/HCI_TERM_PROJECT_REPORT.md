# รายงานโครงงานภาคการศึกษา (Term Project Report)
## DeepCore Tycoon: เกมจำลองธุรกิจเหมืองแร่ 3 มิติแบบมุมมองบุคคลที่หนึ่ง (Stylized Low-Poly 3D FPS Mining Tycoon)

| รายละเอียดโครงงาน | ข้อมูล |
| :--- | :--- |
| **รายวิชา** | 204365 Human-Computer Interaction (ปฏิสัมพันธ์ระหว่างมนุษย์กับคอมพิวเตอร์) |
| **สัดส่วนคะแนน** | **30%** ของคะแนนรวมรายวิชา |
| **กำหนดส่ง** | 8 มกราคม 2570 เวลา 23:59 น. (Mango Canvas) |
| **ชื่อระบบ / เกม** | **DeepCore Tycoon — The Forge Edition** |
| **ผู้จัดทำ / Repository** | Vector033 — [`deepforge-tycoon`](https://github.com/Vector033/deepforge-tycoon) |
| **เอนจินและเทคโนโลยี** | Unity 6 (`6000.7.1f1`, Universal Render Pipeline — URP `17.7.0`), Blender `5.3.1`, FFmpeg, C# |
| **แพลตฟอร์มเป้าหมาย** | Windows Desktop Standalone (`Builds/Windows/DeepCoreTycoon.exe`) |

---

## ตารางสรุปความสอดคล้องตามเกณฑ์การประเมิน (Evaluation Rubric Mapping — 30%)

| เกณฑ์การประเมิน (Rubric Criterion) | น้ำหนัก | ตำแหน่งหลักฐานในรายงานและคลังซอร์สโค้ด |
| :--- | :---: | :--- |
| **1. System-Wide Design Thinking** *(Empathize, Define, Ideate, Prototype, Test)* | **8%** | **บทที่ 1** (Target User Persona, 8-Box Empathy Map, Telemetry จากวิดีโออ้างอิง, Define/HMW, Ideate + Mermaid 4-Scene Flowchart, Wireframe Specs, 5-Iteration Test Log) |
| **2. เกม 3 มิติอย่างน้อย 4 ฉากและเครื่องมือพัฒนา** *(4 Scenes, C#/URP, Blender, Audio, Docs)* | **10%** | **บทที่ 2** (`01_MainMenu_Hub`, `02_TrainingOutpost`, `03_DeepCore_OpenWorld` 5 ชั้นไร้รอยต่อ, `04_CoreSanctuary_Victory`, ระบบ Staged Forge, 74 Blender FBX, 63 Audio SFX, คู่มือติดตั้ง/เล่น/Grader Fast-Track) และ `Builds/Windows/DeepCoreTycoon.exe` |
| **3. หลักการและทฤษฎี UX/UI พร้อมภาพประกอบจริง** *(Norman, Nielsen, Fitts, Hick, Gestalt, CogLoad, A11y, Color Rule)* | **8%** | **บทที่ 3** (ตาราง UX/UI Mapping Matrix และบทวิเคราะห์เชิงลึก **18 ภาพ Live Play-Mode Screenshots** `Shot_01`–`Shot_18` บนความละเอียด Full HD 1920×1080) |
| **4. ความโปร่งใสในการใช้ GenAI** *(Prompts, Tools, Models, Hallucination QC)* | **4%** | **บทที่ 4** และไฟล์บันทึกฉบับเต็ม [`PROMPTS_AND_TOOLS_LOG.md`](PROMPTS_AND_TOOLS_LOG.md) |

---

# บทที่ 1: System-Wide Design Thinking (8%)

โครงงานนี้ใช้กระบวนการ **Design Thinking 5 ขั้นตอนอย่างเป็นระบบ** ควบคู่กับหลักการปฏิสัมพันธ์ระหว่างมนุษย์กับคอมพิวเตอร์ (HCI) เพื่อแก้ปัญหาความสับสนทางสายตา (Visual Clutter), การไร้ทิศทางในเหมืองใต้ดิน (Disorientation), ความซับซ้อนในการต่อสายพานโรงหลอม (Tycoon Overload) และความเสี่ยงในการสูญเสียข้อมูลเซฟเกม

---

## 1.1 Empathize: การทำความเข้าใจผู้ใช้งาน

### Target User Persona — "บีม" (Beam)
- **โปรไฟล์:** นักศึกษาวิทยาการคอมพิวเตอร์ / ผู้เล่นเกมแนว Tycoon & Simulation แบบ Casual–Midcore อายุ 20–24 ปี เล่นเกมบนโน้ตบุ๊ก Windows หลังเลิกเรียนครั้งละ 15–30 นาที
- **พฤติกรรมและทักษะ:** คุ้นเคยกับการควบคุม FPS มาตรฐาน (`WASD` + เมาส์) ชอบเห็นตัวเลขรายได้และการอัปเกรดเครื่องจักรเติบโตแบบเป็นขั้นเป็นตอน แต่เบื่อเกมที่ต้องอ่านคู่มือยาวหรือต้องคอยกดแก้บั๊กสายพานที่หลุดขอบ
- **Pain Points สำคัญ:**
  1. ลงไปขุดใต้ดินแล้ว **หลงทางกลับฐานไม่ถูก** หรือไม่รู้ว่าเหลือระยะอีกกี่เมตร
  2. กดซื้อเครื่องจักรในโหมดก่อสร้างแล้วไม่รู้ว่าต้องวางเรียงลำดับอย่างไรให้ได้โบนัสสูงสุด
  3. เสียดายเวลาเมื่อเข้าเกมใหม่แล้วไม่รู้ว่ากด `Continue` จะโหลดเซฟไหน หรือกด `New Game` จะเผลอลบเซฟเก่าทิ้งหรือไม่

### Empathy Map (8 มิติ)

| มิติ | ข้อมูลเชิงลึกจากผู้ใช้งาน (User Insights) | การนำไปออกแบบระบบใน DeepCore Tycoon |
| :--- | :--- | :--- |
| **Say** *(พูดอะไร)* | "อยากขุดแร่เพลินๆ เห็นเงินไหลเข้าสายพาน แล้วปลดล็อกเครื่องจักรใหม่เร็วๆ ไม่อยากอ่านข้อความเยอะ" | ป้อนป๊อปอัปตัวเลข `-$36 CRIT!` / `+$840` ทันที (`<100 ms`) และใช้โควตาข้อความ HUD แบบสั้น |
| **Think** *(คิดอะไร)* | "อีเต้อร์ที่มีอยู่ตอนนี้ขุดก้อนน้ำแข็งตรงหน้าได้ไหม? ถ้าลงลึกไปเรื่อยๆ จะออกมายังไง?" | แถบเป้าหมายกลางจอแสดงผลแบบเรียลไทม์ (เขียวขุดได้ / แดงถูกล็อกพร้อมบอก Tier ที่ต้องใช้) + ปุ่ม `[H]` Emergency Recall กลับฐาน |
| **Do** *(ทำอะไร)* | กดคลิกซ้ายรัวๆ เวลาขุด, วิ่งสลับไปมาระหว่างหน้าเหมืองกับ Hopper, กด `Tab`/`B` สลับบ่อย | รองรับการกดค้าง 3-Hit Combo, `[Q]` Dash เพื่อหลบมอนสเตอร์/เดินทางไว, และ Shortcut `[1]`–`[8]` วางเครื่องในโหมด `[B]` Build |
| **Feel** *(รู้สึกอย่างไร)* | ฟินเมื่อได้แร่หายากและอัปเกรด Pickaxe แต่หงุดหงิดทันทีเมื่อกระเป๋าเต็มแล้วยังไม่ทันสังเกต หรือเผลอกดทับเซฟเก่า | แถบกระเป๋าเปลี่ยนเป็นสีแดง `8/8 FULL!` + แจ้งเตือนมุมขวาบน และเพิ่ม **3-Slot Save Drawer + Confirmation Modal** ป้องกันการกดพลาด |
| **Hear** *(ได้ยินอะไร)* | เสียงขุดหินโลหะ, เสียงทุ้ม-แหลมเมื่อขุดแร่ระดับสูงขึ้น, เสียงเหรียญและเครื่องจักรโรงหลอมทำงาน | สร้างคลังเสียง Foley จริง `63` คลิป (`28` banks) + `4` Biome BGM Loops + Pitch Escalation ตามคอมโบขุด |
| **See** *(เห็นอะไร)* | ป้ายเรืองแสงบอกพื้นที่สร้าง (`Socket_01..10`), เส้นทางลูกศรนำทางสู่เควสต์, สีและสัญลักษณ์แยกแร่ `Tin` จนถึง `Celestial Prismatic` | แยกเฉดสีทฤษฎี **60-30-10** ในแต่ละไบโอม พร้อมสัญลักษณ์คู่ขนาน (Colorblind Dual-Coding `○ ◆ ▲ ★ ✦`) |
| **Pains** *(ปัญหาที่พบ)* | หลงทางในถ้ำ, วาง Auto-Miner ผิดที่, สู้บอสด้วย Pickaxe เริ่มต้นไม่ได้คำเตือน, กดทับเซฟ | บังคับ Auto-Miner วางได้เฉพาะ Socket ด้านตะวันตก, ขึ้นคำเตือน `"ARMORED! NEED T+"` เมื่อเกราะมอนสเตอร์หนากว่าเครื่องมือ, มีหน้าต่างยืนยัน 2 ขั้น |
| **Gains** *(สิ่งที่คาดหวัง)* | ระบบ Staged Forge ที่เข้าใจง่ายในพริบตา มีระบบ Prestige เล่นซ้ำได้ และปลอดภัยต่อไฟล์เซฟ | ยุบสายพานซับซ้อนเป็น **Staged Forge U-Pad 10 ช่อง** (`Washer ➔ Smelter ➔ Press ➔ Infuser ➔ Duplicator`), Prestige สะสมโบนัส `+25% Ore Value` |

### การวิเคราะห์ UX Telemetry จากวิดีโอเกมอ้างอิง
จากการศึกษาวิดีโอเกมเพลย์และเกมอ้างอิง (*Ultimate Mining Tycoon* และ *The Forge*):
- ผู้เล่นสูญเสียเวลาช่วงต้นเกมเฉลี่ย 15–20% หากไม่มีลำดับนำทางจากฐานไปจุดขุด -> แก้ด้วย **Tutorial Outpost แยกเป็น Scene 2** + ลูกศร Chevron บนพื้นและเข็มทิศ 3 มิติพร้อมระยะเมตรแบบเรียลไทม์ (`Live Route Distance`)
- หน้าจอบนเกมจำลองส่วนใหญ่มักเต็มไปด้วยปุ่มซื้อขนาดเล็กกระจัดกระจาย -> แก้ด้วยการจัดกลุ่ม HUD 4 มุม (Gestalt Proximity) และจำกัด Upgrade Shop เหลือ **3 แท็บ × 3 การ์ด** (Hick's Law)

---

## 1.2 Define: การนิยามปัญหาและเป้าหมาย (Problem Statement & HMW)

- **Problem Statement:** ผู้เล่นเกมขุดแร่ 3 มิติมุมมองบุคคลที่หนึ่งมักประสบภาวะ **Cognitive Overload** จากการต้องบริหารหลายระบบพร้อมกัน (การสำรวจ 3 มิติ การต่อสายพานโรงงาน การต่อสู้ และความปลอดภัยของข้อมูลเซฟ) ส่งผลให้หลงทาง ใช้เครื่องจักรผิดลำดับ หรือกดพลาดทำให้สูญเสียความก้าวหน้า
- **How Might We (HMW) Questions:**
  1. *HMW ทำให้ผู้เล่นรู้ได้ทันทีภายในเสี้ยววินาทีโดยไม่ต้องอ่านคู่มือว่า ก้อนแร่หรือผนังหินข้างหน้าขุด/ระเบิดได้หรือไม่ด้วยเครื่องมือปัจจุบัน?*
  2. *HMW ออกแบบสายพานโรงหลอมแบบหลายขั้นตอน (Staged Forge) ให้ผู้เล่นเข้าใจลำดับและวางเครื่องได้ถูกต้องตั้งแต่ครั้งแรก?*
  3. *HMW ป้องกันความผิดพลาดที่มีต้นทุนสูง (High-Cost Errors) เช่น การกด New Game ทับเซฟเดิม การลบเซฟ หรือการกด Prestige รีเซ็ตเงิน โดยยังคงความรวดเร็วในการใช้งาน?*

---

## 1.3 Ideate: แนวคิดหลักและผังการไหลของเกม (Core Loop & 4-Scene Flowchart)

เกมถูกออกแบบเป็น **Stylized Low-Poly 3D FPS Mining Tycoon** ที่ผสาน **Core Mining Loop** เข้ากับ **Staged Forge Conveyor Line**:
1. **Explore & Mine:** วิ่งสำรวจ 5 ชั้นความลึกไร้รอยต่อใน Scene 3 -> ใช้ `[1]` Pickaxe Combo 3 จังหวะ, `[2]` Dynamite ระเบิดทางลับ, หรือ `[3]` Ore Scanner สแกนแร่ผ่านผนัง
2. **Deposit & Staged Forge Refine:** กลับฐาน (`[H]` Recall หรือเดินขึ้นทางลาด) ➔ กด `[E]` เทแร่เข้า **Refinery Hopper** ➔ แร่ไหลผ่าน **U-Pad 10 Sockets** ตามลำดับ (**Washer `×1.2` ➔ Blast Smelter `×1.35` + สถานะร้อน `8s` ➔ Forge Press `×1.5` ขณะร้อน ➔ Cryo Infuser `×1.6` ➔ Duplicator `1→2`** + โบนัส **Masterwork Synergy `+15%`**) ➔ ขายที่ **Seller Terminal**
3. **Combat, Boss Gate & Victory:** นำรายได้และ **✦ Forge Essence** (จากการสกัดแร่พิเศษหรือโค่นมอนสเตอร์/บอส) ไปอัปเกรด Pickaxe `T1–T6`, สร้าง **Core Extractor (`$35,000 + 5✦`)** เพื่อปลดล็อก Scene 4 Core Sanctuary และเลือก **Prestige (`+25% Ore Value`)**

```mermaid
flowchart TD
    S1["01_MainMenu_Hub<br/>3-Slot Save Drawer · Continue Preview<br/>Settings · Controls Guide [F1]"] -->|New Game / Load Slot| S2["02_TrainingOutpost<br/>ฝึกขุด-แดช [Q]-เทเข้า Hopper-สร้าง Smelter"]
    S1 -->|Continue Slot in Scene 3| S3_S
    S2 -->|Express Mine Portal [E]| S3_S["03_DeepCore_OpenWorld<br/>Layer 0: Surface Valley + Staged Forge U-Pad"]
    
    S3_S -->|"ทางลาดลง (T1–T2)"| S3_D1["Layer 1: Deep Mine Shaft (-18m)<br/>Iron, Cobalt + Basalt Wall"]
    S3_D1 -->|"ระเบิด Dynamite [2] / ทางลาดลง"| S3_D2["Layer 2: Crystal Cavern (-30m)<br/>Crystal, Frost Star + Crystal Crawler"]
    S3_D2 -->|"T3 Cobalt Pickaxe ทุบ Frozen Gate"| S3_D2B["Layer 2B: Frostspire Vault (-36m)<br/>Ice Golem Boss + T6 Altar Relic"]
    S3_D1 -->|"ทางลาดลงสู่ชั้นลาวา"| S3_D3["Layer 3: Abyssal Caldera (-56m)<br/>Uranium, Magmaite, Unobtainium, Celestial + Forge Queen"]
    
    S3_D3 -->|"กลับฐาน [H] -> สะสม $35k + 5✦ -> Build Core Extractor"| S4["04_CoreSanctuary_Victory<br/>Trophy Hall · Telemetry Board"]
    S4 -->|"Prestige Modal (+25% Value · Core Cost ×1.6^P)"| S3_S
    S4 -->|Return to Menu| S1
```

---

## 1.4 Prototype: ข้อกำหนดโครงร่างหน้าจอหลัก (Wireframes & Layout Specs)

1. **Main Menu & 3-Slot Save Drawer (`01_MainMenu_Hub`):** แบ่งซ้ายเป็น Scrim Panel (`380px`) วางปุ่มขนาดใหญ่ (`340×54px`) ตาม Fitts's Law พร้อมข้อความพรีวิว 2 บรรทัดบนปุ่ม `CONTINUE` (`Slot # · Layer · Cash · Tier`) และเปิด Drawer ด้านขวาเมื่อกดเลือกสล็อตเซฟ (`Load / Overwrite / Delete / New Game`)
2. **In-Game 4-Corner FPS HUD (`HUDController`):** ยึดขอบจอทั้ง 4 มุมด้วยหลัก Gestalt Proximity ทิ้งพื้นที่กลางจอ >70% ให้ผู้เล่นมองเห็นโลก 3 มิติได้เต็มตา (มุมซ้ายบน: เงิน & ภารกิจ; บนกลาง: เข็มทิศ & นาฬิการีเซ็ต; ขวาบน: Next Goal & Key Hints; ล่าง: Backpack Bar + Hotbar `[1–3]` + Dash Status)
3. **Upgrade Shop (`UpgradeShopUI`):** โครงสร้าง `3 Tabs (Tools / Tycoon / Tech) × 3 Cards/Tab` ไม่ต้องเลื่อน Scrollbar ลดความลังเลตาม Hick's Law
4. **Pause & Error-Prevention Modals (`PauseMenuUI`, `ConfirmModalDialog`):** หน้า Pause แสดงชื่อสล็อตปัจจุบัน ปุ่ม `SAVE GAME`, `HELP [F1]`, `RESET DEFAULTS`, แถบเลื่อน `%` พร้อม `FOV (60°–100°)` และลิ้นชัก `GRADER FAST-TRACK TOOLS` ที่ยืดขอบหน้าต่างรองรับอัตโนมัติ

---

## 1.5 Test: บันทึกการทดสอบและปรับปรุงเชิงวนซ้ำ (5-Iteration Playtest & Refinement Log)

| รอบทดสอบ | จุดบกพร่องที่ค้นพบ (Observed Defect) | การแก้ไขเชิงระบบ (Implemented Fix) | ผลการตรวจสอบหลังแก้ไข (Verification) |
| :---: | :--- | :--- | :--- |
| **Iter 1** *(Phase C–D)* | **Invisible Barriers & Z-Fighting:** ทางลงเหมืองและสะพานลาวามี Collider กั้นเดินไม่ผ่าน รวมถึงมีแผ่นหินวางซ้อนกันทำให้ Texture กะพริบ | เปลี่ยน Disc Collider เป็น Convex MeshCollider, แยก Collider สะพาน/ราวสะพาน, ใช้ `Terrain.SetHoles` เจาะปากถ้ำ และจัดระยะเยื้อง | `AuditAll4Scenes = 0`, `ZFightingCandidates = 0`, เดินสำรวจอัตโนมัติผ่านทั้ง `14/14` จุด (`WalkAllOK=True`) |
| **Iter 2** *(V3.1 Quest & Portal)* | **Cognitive Overload & Portal Bypass:** เริ่มเกมมีเควสต์ 4 บทโผล่พร้อมกัน และบางจุดเดินลัดข้ามกำแพงหินที่ต้องระเบิดได้ รวมถึงระยะทางในเควสต์คงที่ไม่ลดตามการเดินจริง | กั้นให้รับเควสต์ทีละบทผ่าน Foreman Moro (`WaitingMoro=True`), อุดขอบโพรงหินทั้ง `9` จุด (`SealPortalJunction`), และใช้ `QuestManager.GetLiveRouteDistance` นับถอยหลังเมตรจริง | `PreAcc=0` (รับเควสต์ทีละขั้น), `LIVE_DIST far=12.5 near=4.0 MonotonicOK=True` |
| **Iter 3** *(Balance & Audio)* | **Audio Quality & Tier Skip:** เสียง SFX แบบคลื่นสังเคราะห์ฟังดูแบน, ปลายหัว T6 Relic หันขึ้นผิดทิศ, และสามารถนำระเบิดมาทำลาย Frozen Gate เพื่อข้าม Pickaxe T3 รวมถึงวาง Drill บนสายพานได้ | เปลี่ยนใช้คลังเสียง Foley CC0 `63 WAVs` + `4 OGG`, หมุนใบมีด T6 ใน Blender (`rot_base - sy * 28`), ตั้งประตู Frozen Gate เป็น Blast-Proof, และจำกัด Drill เฉพาะ 2 Socket ตะวันตก | `LoadedBanks=28/28`, `FrozenGateBlockedBomb=True`, `AltarBlockedWithoutT5=True`, `DrillSocketsCount=2, BeltRejectsDrill=True` |
| **Iter 4** *(HCI Polish Suite)* | **Save Overwrite Risk & Missing Guide:** กด Continue ไม่รู้โหลดเซฟไหน, เสี่ยงเผลอลบ/ทับเซฟ, ไม่มีปุ่มเซฟแมนนวล, และขาดระบบช่วยคนตาบอดสีในโหมด Build | พัฒนาระบบ **3-Slot Save Manager**, `ConfirmModalDialog` ก่อนทับ/ลบ/Prestige, ปุ่ม `SAVE GAME` + Toast `"✓ SAVED SLOT #"`, `[F1]` Help Modal, FOV Slider และไอคอน `✓/✕` | `HCI_QA`: `Slot2Ok=True`, `RecentSlot=1`, `SavedEvents=4`, `Fov85=85`, `HelpToggleOk=True`, `MenuOK=True` |
| **Iter 5** *(Phase E Screenshot QA)* | **UI Overlap Spotted in Live Shots:** จากการตรวจภาพ `Shot_10` พบหัวข้อ `✦ DEEPCORE CONTROLS & GAME GUIDE [F1]` ชิดชนปุ่ม `CLOSE [ESC]` และใน `Shot_08` ปุ่ม `TRIGGER MINE COLLAPSE NOW` ล้นขอบล่าง `PausePanel` (`h=770`) เมื่อขยายลิ้นชัก | ปรับขนาดกรอบข้อความ `HelpTitle` (`-216px` margin) ใน `HUDController.cs` และขยายความสูง `PausePanel` เป็น `865f` อัตโนมัติเมื่อเปิดลิ้นชักใน `PauseMenuUI.cs` พร้อมถ่ายภาพซ้ำและ Build `.exe` ใหม่ | ตรวจซ้ำภาพ `Shot_10` และ `Shot_08` พบขอบกรอบพอดีสมบูรณ์ 100%, `AuditTotalIssues=0`, `DeepCoreTycoon.exe` Build `Errors=0` (`575,488 bytes`) |

---

# บทที่ 2: การพัฒนาเกม 3 มิติและเอกสารทางเทคนิค (10%)

## 2.1 สถาปัตยกรรมทั้ง 4 ฉาก (4 Unity Scenes & Seamless World)

1. **`01_MainMenu_Hub`:** ฉากเมนูหลักพร้อมมุมมองเหมือง 3 มิติแบบเรียลไทม์, ระบบพรีวิว `CONTINUE`, ลิ้นชัก **3-Slot Save Manager**, หน้าตั้งค่า **Controls & Accessibility** (ปรับ `Sensitivity`, `% Volume`, `Colorblind Mode`, `Reduce Screen Shake`, `FOV 60°–100°`, `Reset Defaults`) และคู่มือ `[F1]`
2. **`02_TrainingOutpost`:** ด่านฝึกสอนแบบปิดเพื่อจำกัด Cognitive Load ช่วงเริ่มต้น ผู้เล่นฝึกตี Combo 3 จังหวะ, แดช `[Q]`, เทแร่ใส่ Hopper, สร้าง Ore Washer/Blast Smelter เบื้องต้น และก้าวผ่าน **Express Mine Portal** เข้าสู่โลกเปิดหลัก
3. **`03_DeepCore_OpenWorld`:** โลกเหมือง 3 มิติขนาดใหญ่ไร้หน้าจอโหลดระหว่างชั้น แบ่งเป็น **5 โซนตามความลึก**:
   - **Layer 0 — Surface Valley:** ฐานโรงหลอม **Staged Forge U-Pad (10 Sockets)** + 2 Auto-Miner Drill Sockets ด้านตะวันตก, Foreman Moro NPC, Seller Terminal และปากทางเข้าเหมือง
   - **Layer 1 — Deep Mine Shaft (`-18m`):** อุโมงค์หินชนวนขรุขระพร้อมแร่ Iron/Cobalt และกำแพงหินสำหรับระเบิดทาง
   - **Layer 2 — Crystal Cavern (`-30m`):** ถ้ำเรืองแสงสีม่วง-น้ำเงิน มี Crystal Spire, Secret Crystal Wall สำหรับระเบิดด้วย `[2] Dynamite`, และมอนสเตอร์ **Crystal Crawler**
   - **Layer 2B — Frostspire Vault (`-36m`):** เข้าถึงได้หลังใช้ Pickaxe Power `≥ 40` (`T3 Cobalt`) ทุบ **Frozen Gate Seal** ที่กันระเบิด พบ **Ice Golem Boss** และ **Fallen Forge Altar** สำหรับปลดล็อก Relic `T6`
   - **Layer 3 — Abyssal Caldera (`-56m`):** ถ้ำลาวาสีทอง-ดำ-แดง มีสะพานข้ามบ่อลาวา, **Magma Golem**, แร่ระดับสูง (Uranium / Magmaite / Unobtainium / Celestial Prismatic) และบอส **Forge Queen**
4. **`04_CoreSanctuary_Victory`:** โถงศักดิ์สิทธิ์แห่งความสำเร็จหลังจากสร้าง `Core Extractor` สำเร็จ แสดงแท่น Telemetry สถิติการเล่นทั้งรัน (เวลา, เงินรวม, จำนวนแร่, จำนวนมอนสเตอร์) และแท่น **Prestige Crystal** สำหรับเลือกทำ Prestige (มี Confirmation Modal ยืนยันสิทธิ์)

---

## 2.2 ระบบการเล่นหลักและสมดุลเศรษฐกิจ (Core Game Systems — Verbatim Code Specs)

### ก. ระดับอีเต้อร์ (6 Pickaxe Tiers — `PickaxeCatalog`)
| Tier | ชื่อเครื่องมือ | Power | ความเร็วขุด | ราคาอัปเกรด | คุณสมบัติพิเศษ / เงื่อนไขปลดล็อก |
| :---: | :--- | :---: | :---: | :---: | :--- |
| **T1** | Iron Pickaxe | `10` | `1.00x` | `$0` (เริ่มต้น) | ขุด Pebble, Copper, Iron พื้นฐาน |
| **T2** | Stonewake Hammer-Pick | `22` | `1.00x` | `$600` | `+20% Breakable Rock DMG`, เจาะเกราะ `Crystal Crawler` |
| **T3** | Cobalt Crystal Pickaxe | `40` | `1.10x` | `$2,200` | ทำลาย **Frozen Gate Seal** (Blast-Proof), เจาะเกราะ `Magma Golem` |
| **T4** | Frostspire Prismatic Pickaxe | `65` | `1.15x` | `$6,500` | `+25% Rare Luck`, เจาะเกราะ `Ice Golem` |
| **T5** | Abyssal Dragon-Head Pickaxe | `95` | `1.20x` | `$16,000` | `+35% Boss DMG`, เจาะเกราะ `Forge Queen` (เงื่อนไขปลดล็อก T6) |
| **T6** | Heavenly Core Relic Pickaxe | `140` | `1.30x` | `$12,000 + 3✦` | `+50% Luck + AoE Spark` (รับได้ที่ Altar หลังชนะ Ice Golem + มี T5) |

### ข. ระบบแร่ทั้ง 10 ชนิดและสัญลักษณ์ Colorblind Dual-Coding (`OreCatalog`)
| ชนิดแร่ | ระดับความหายาก | Rarity Glyph | ราคาพื้นฐาน | Power ขั้นต่ำ | ประเภทหิน (Rock Archetype) |
| :--- | :---: | :---: | :---: | :---: | :--- |
| **Tin** | Common | `○` | `$15` | `5` | Pebble |
| **Copper** | Common | `○` | `$22` | `8` | Pebble / Iron Boulder |
| **Iron** | Uncommon | `◆` | `$40` | `10` | Iron Boulder |
| **Cobalt** | Uncommon | `◆` | `$85` | `20` | Cobalt Basalt |
| **Crystal** | Rare | `▲` | `$150` | `25` | Crystal Spire |
| **Frost Star** | Rare | `▲` | `$220` | `40` | Frost Star Cluster |
| **Uranium** | Epic / Mythic | `★` | `$360` | `55` | Volcanic Magma |
| **Magmaite** | Epic / Mythic | `★` | `$480` | `65` | Volcanic Magma |
| **Unobtainium** | Relic / Exotic | `✦` | `$750` | `85` | Volcanic Magma / Celestial |
| **Celestial Prismatic** | Relic / Exotic | `✦` | `$1,100` | `95` | Celestial Prismatic / Frost Star |

### ค. สายพานโรงหลอมอัจฉริยะ (Staged Forge & Factory Machines — `FactoryCatalog`)
1. **Ore Washer (`$400`):** คูณมูลค่า **`×1.2`** และล้างคราบตะกรัน (ป้องกันตัวคูณลดเหลือ `0.95x` ที่ Smelter)
2. **Blast Smelter (`$850`):** หลอมแร่เป็นแท่งร้อน **`×1.35`** พร้อมจับเวลาความร้อน **`8s`**
3. **Forge Press (`$1,600`):** ตีขึ้นรูปคูณ **`×1.5`** *(ทำงานเต็มประสิทธิภาพเมื่อก้อนแร่ยังมีสถานะร้อน)*
4. **Cryo Infuser (`$3,200`):** ชุบเย็นผนึกคริสตัล **`×1.6`** + โอกาสสกัด **✦ Forge Essence** *(ครบ 4 ขั้นรับโบนัส **+15% Masterwork Synergy**)*
5. **Duplicator (`$5,500`):** แยกโคลนแท่งแร่จาก `1 ➔ 2` ชิ้น
6. **Turbo Roller (`$750`):** เร่งความเร็วสายพาน **`1.6×`** และต่ออายุความร้อน **`+4s`**
7. **Auto-Miner (`$4,500`):** ขุดแร่ยุคต้น (`Tin / Copper / Iron` รอบละ `4.0s`) — **วางได้เฉพาะ 2 Socket ตะวันตก (`AutoMiner_01`, `AutoMiner_02`)** เพื่อป้องกันการวางซ้อนบนสายพานหลัก
8. **Core Extractor (`$35,000 + 5✦`):** เครื่องจักรชนะเกม — เมื่อ Prestige รอบที่ $P$ ราคาเงินของ Core Extractor จะปรับเป็น $\$35{,}000 \times 1.6^P$ ขณะที่ราคาอุปกรณ์และพลังมอนสเตอร์คงที่เพื่อความยุติธรรม

---

## 2.3 คลังโมเดล 3 มิติและเสียงประกอบแบบ Custom Pipeline

- **โมเดล 3 มิติ (`Blender 5.3.1` ➔ Unity `.fbx`):** สร้างด้วยสคริปต์อัตโนมัติ `scripts/blender/generate_all_assets.py` รวม **`74` ไฟล์ `.fbx`** (Pickaxes `T1–T6`, หินแร่ทั้ง `7` ต้นแบบ, เครื่องจักรโรงหลอมทั้ง `8` ชนิด, ชุดเสา/ซุ้มประตู/สะพาน/แท่น Altar/มอนสเตอร์ Low-Poly และต้นสน) ทุกชิ้นควบคุม Poly Budget (`< 2,500 tris`), Pivot ตรงฐาน และตั้งค่า URP Materials ผ่าน `Palette.cs` (`0` Material Error)
- **ระบบเสียง Real-Foley (`scripts/audio/build_audio_bank.py`):** ตัดต่อและปรับแต่งด้วย FFmpeg รวม **`63` ไฟล์เสียง `.wav`** จัดกลุ่มเป็น **`28` Random Audio Banks** พร้อมระบบ Pitch/Volume Jitter กันเสียงซ้ำซาก, **`4` Biome BGM Loops (`.ogg`)**, และ **`12`-Voice 3D Spatial Audio Pool** รองรับเสียงฝีเท้าตามพื้นผิว เสียงเคาะแร่ 3 ระดับ เสียงคริสตัลของ `Crystal Crawler` และเสียงบอสคำรามแยกเฉพาะ

---

## 2.4 คู่มือการติดตั้ง การควบคุม และระบบ Grader Fast-Track

### การเปิดเล่นทันที (Windows Standalone Build)
1. ไปที่โฟลเดอร์ `Builds/Windows/` ใน Repository
2. ดับเบิลคลิกไฟล์ **`DeepCoreTycoon.exe`** (ขนาด `575,488 bytes`, Build ล่าสุดผ่านการตรวจสอบ `Errors=0`)

### การเปิดผ่าน Unity Editor (สำหรับตรวจซอร์สโค้ด/ฉาก)
1. เปิดด้วย **Unity Hub (`6000.7.1f1`)** ชี้ไปที่โฟลเดอร์ `MiningTycoon3D/`
2. เปิดฉากเริ่มต้น `Assets/Scenes/01_MainMenu_Hub.unity` แล้วกดปุ่ม Play

### ผังการควบคุม (Controls Reference)
| ปุ่มกด | หน้าที่การทำงาน |
| :--- | :--- |
| `W / A / S / D` + `Shift` + `Space` | เคลื่อนที่ วิ่งไว (Sprint) และกระโดด |
| `Mouse` | หันมุมกล้อง FPS (ปรับความไวและ `FOV 60°–100°` ได้ใน Settings) |
| `Left-Click (LMB)` | กวัดแกว่ง Pickaxe คอมโบ 3 จังหวะ / โจมตี / วางเครื่องจักรในโหมด Build |
| `Q` | **Combat Dash Dodge** พร้อมระยะ Invulnerability `0.30s` |
| `E` | โต้ตอบกับ Foreman Moro, เทแร่เข้า Hopper, ใช้ Portal/Altar |
| `1 / 2 / 3` | สลับ Hotbar (`[1]` Pickaxe, `[2]` Dynamite Bomb, `[3]` Ore Scanner Pulse) |
| `B` / `1–8` / `X` | เปิดโหมดสร้างโรงงาน (Build Mode) / เลือกเครื่องจักร / รื้อถอนคืนเงิน 100% |
| `H` *(กดค้าง)* | **Emergency Recall** วาร์ปกลับหน้าฐานโรงหลอมพร้อมแร่เต็มกระเป๋า |
| `Tab` / `F1` / `Esc` | เปิดร้านอัปเกรด (`Upgrade Shop`) / คู่มือด่วน (`Controls Guide`) / หยุดเกม (`Pause`) |

> **สำหรับอาจารย์ผู้ตรวจ (Grader Fast-Track Tools):** ในเมนู Pause `[Esc]` สามารถกดเปิดแถบ **`GRADER FAST-TRACK TOOLS (EXPAND / HIDE)`** เพื่อทดสอบเสกเงิน `+$1,000` / `+$10,000`, เพิ่ม `+5 ✦ Essence`, ปลดล็อกอุปกรณ์ทั้งหมด (`Unlock All Gear`), วาร์ปข้ามฉาก `S1–S4` หรือทดสอบเหตุการณ์เหมืองถล่ม (`TRIGGER MINE COLLAPSE NOW`) ได้ทันที

---

# บทที่ 3: การวิเคราะห์หลักการและทฤษฎี UX/UI พร้อมภาพประกอบจริง (8%)

## 3.1 ตารางสรุปการเชื่อมโยงทฤษฎี UX/UI (UX/UI Theories Matrix)

| ทฤษฎี / หลักการ HCI | ภาพหลักฐาน | องค์ประกอบจริงใน DeepCore Tycoon |
| :--- | :---: | :--- |
| **Norman: Affordance** | `Shot_01` | ปากกรวย **Refinery Hopper** ทรงลาดเอียงขอบทอง + แถบเรืองแสงเขียวและป้าย `[E] Deposit 3 Ores into Hopper` |
| **Norman: Signifiers** | `Shot_02` | Crosshair กลางจอเปลี่ยนสีเขียว + แถบ HP เป้าหมาย `Pebble` + เข็มทิศบอกระยะจริง (`3m — Pebble`) |
| **Norman: Constraints & Anti-Affordance** | `Shot_03` | Crosshair และแถบเป้าหมายเปลี่ยนเป็นสีแดงล็อกเป้า `Frozen Gate Seal` พร้อมคำเตือน `Blast-Proof! Requires T4 Frostspire (Power 65)` |
| **Norman: Feedback (`<100 ms`)** | `Shot_04` | ตัวเลขเด้งทันที `-36 CRIT!`, `+$840`, และ `+15% MASTERWORK SYNERGY` พร้อม Pitch เสียงโลหะ/เหรียญ |
| **Norman: Spatial Mapping** | `Shot_05` | พื้นที่วางแบบโฮโลแกรมสีเขียวตรงตามทิศไหลของลูกศรบนสายพาน U-Pad และแถบเลข `1–8` ที่แมปตามตำแหน่ง |
| **Nielsen #1: Visibility of System Status** | `Shot_06` | แถบ `BACKPACK 8/8 FULL!` สีแดงมุมล่างซ้าย + เป้าหมายมุมขวาบน + Toast `✓ SAVED SLOT 1` |
| **Nielsen #2: Match System & Real World** | `Shot_07` | แนวคิดสายพานโรงหลอมจริง: ล้าง (Washer) ➔ เตาหลอม (Smelter) ➔ แท่นอัด (Press) ➔ ชุบเย็น (Infuser) |
| **Nielsen #3: User Control & Freedom** | `Shot_08` | เมนู Pause แสดงสล็อตที่ใช้งาน, ปุ่ม `SAVE GAME`, `RESUME`, `MAIN MENU`, `QUIT`, `RESET DEFAULTS` |
| **Nielsen #5: Error Prevention** | `Shot_09` | **Confirm Modal Dialog** เด้งถามยืนยันแบบ 2 ขั้นก่อนทับเซฟเดิม (`Overwrite`) / ลบเซฟ / ทำ Prestige |
| **Nielsen #6 & #10: Recognition & Help** | `Shot_10` | หน้าต่าง `[F1] CONTROLS & GAME GUIDE` สรุปปุ่มกด, ลำดับ Staged Forge และเกราะมอนสเตอร์ในหน้าเดียว |
| **Fitts's Law** | `Shot_11` | ปุ่ม Main Menu (`340×54px`), ปุ่ม `CONTINUE SAVE` เด่นชัดพร้อมพรีวิว และแถบการ์ด Shop ระยะกดสั้น |
| **Hick's Law** | `Shot_12` | ร้าน Upgrade Shop แบ่งเพียง `3 แท็บ × 3 การ์ด` ลดจำนวนตัวเลือกต่อหน้าจอให้ตัดสินใจได้เร็ว |
| **Gestalt: Proximity & Region** | `Shot_13` | จัดกลุ่ม HUD ทั้ง 4 มุมด้วยกรอบมุมทอง (Corner Brackets) เหลือพื้นที่กลางจอโล่ง >70% |
| **Gestalt: Figure-Ground & Contrast** | `Shot_14` | ถ้ำคริสตัลพื้นม่วงมืดตัดกับแท่งคริสตัลเรืองแสงฟ้า-ชมพูและมอนสเตอร์ Crawler พร้อมป้าย HP |
| **Cognitive Load Theory** | `Shot_15` | ไล่ระดับความซับซ้อนจาก `02_TrainingOutpost` ➔ `Frostspire Vault` ➔ `Abyssal Caldera` (Progressive Disclosure) |
| **Accessibility: Colorblind Dual-Coding** | `Shot_16` | สลับเปิดโหมดตาบอดสีแสดงทั้งไอคอน `○ ◆ ▲ ★ ✦` และ `✓/✕` หน้าปุ่มสายพาน `Washer .. Core [WIN]` |
| **Accessibility: Customization & Comfort** | `Shot_17` | ปรับ `Mouse Sensitivity`, `Music/SFX %`, `Colorblind Mode`, `Reduce Screen Shake`, `FOV (60°–100°)` + `RESET` |
| **60-30-10 Color Rule** | `Shot_18` | ใช้สัดส่วนสี 60% หิน/พื้น Obsidian, 30% แถบเหลืองทอง/โลหะ, 10% จุดนำสายตา Magenta/Cyan ที่โถง Core Sanctuary |

---

## 3.2 บทวิเคราะห์หลักการ UX/UI เชิงลึกทั้ง 18 ภาพ (Live Screenshots Analysis)

### 1) Norman: Affordance — ปากกรวย Refinery Hopper
![Shot 01 Affordance OreHopper](screenshots/Shot_01_Affordance_OreHopper.png)
รูปทรงปากกรวยสี่เหลี่ยมลาดเอียงขนาดใหญ่ขอบสีทองของ **Refinery Hopper** ทำหน้าที่เป็น **Physical/Perceived Affordance** ที่สื่อทันทีว่าคือจุดรับแร่เข้าสายพาน เสริมด้วยแถบไฟสถานะสีเขียวด้านข้างและข้อความคำสั่ง `[E] Deposit 3 Ores into Hopper`

### 2) Norman: Signifiers — ตัวชี้วัดการขุดและระยะทางเรียลไทม์
![Shot 02 Signifiers CrosshairWall](screenshots/Shot_02_Signifiers_CrosshairWall.png)
เมื่อกากบาทกลางจอชี้ตรงก้อนแร่ `Pebble` ระบบแสดง **Signifier 3 ชั้นพร้อมกัน** คือ จุดเล็งเปลี่ยนเป็นสีเขียว, กรอบชื่อพร้อมแถบพลังชีวิตก้อนหิน และเข็มทิศด้านบนคำนวณระยะเดินจริง `3m — Pebble`

### 3) Norman: Constraints & Anti-Affordance — การล็อกพื้นที่ด้วยระดับเครื่องมือ
![Shot 03 AntiAffordance LockedOre](screenshots/Shot_03_AntiAffordance_LockedOre.png)
เพื่อป้องกันความสับสนว่าทำไมกำแพงน้ำแข็ง `Frozen Gate Seal` จึงขุดด้วยระเบิดหรืออีเต้อร์เริ่มต้นไม่ได้ ระบบแสดง **Anti-Affordance** โดยเปลี่ยน Crosshair และแถบเตือนกลางจอเป็นสีแดงเข้มทันทีพร้อมระบุเหตุผลชัดเจน (`Blast-Proof! Requires T4 Frostspire (Power 65)` / T3 Cobalt Pickaxe)

### 4) Norman: Immediate Feedback (`< 100 ms`) — การตอบสนองเมื่อขุดและขายแร่
![Shot 04 Feedback MiningAndSeller](screenshots/Shot_04_Feedback_MiningAndSeller.png)
ทุกจังหวะการตีติดคริติคอลและการขายแร่ปลายสายพานจะให้ผลป้อนกลับทันทีภายใน `< 100 ms` ผ่านป๊อปอัปตัวเลขแยกตำแหน่งไม่ซ้อนทับกัน (`-36 CRIT!`, `+$840`, และ `+15% MASTERWORK SYNERGY`) ควบคู่เสียงเอฟเฟกต์และการสั่นหน้าจอเบาๆ

### 5) Norman: Spatial Mapping — การจับคู่ทิศทางในโหมดสร้างโรงงาน
![Shot 05 SpatialMapping PadBuild](screenshots/Shot_05_SpatialMapping_PadBuild.png)
ในโหมด Build `[B]` เงาโฮโลแกรมสีเขียวของ `Blast Smelter` จะสแนปเข้ากับช่อง `Socket_04` บนรางลูกศรสีเหลืองอย่างพอดี ทำให้ทิศทางขาเข้า-ขาออกตรงกับสายพานโดยผู้เล่นไม่ต้องหมุนมุมเครื่องจักรเองให้ผิดพลาด

### 6) Nielsen #1: Visibility of System Status — สถานะกระเป๋าเต็มและ Auto-Save
![Shot 06 Nielsen1 BackpackFull](screenshots/Shot_06_Nielsen1_BackpackFull.png)
ทันทีที่ขุดครบโควตากระเป๋า แถบล่างซ้ายจะเปลี่ยนเป็นสีแดง `BACKPACK 8/8 FULL!`, มุมขวาบนขึ้นคำแนะนำให้กลับ Hopper, และเมื่อบันทึกเกมระบบจะแสดงป้าย **`✓ SAVED SLOT 1`** พร้อมวันเวลาให้เห็นชัดเจน

### 7) Nielsen #2: Match Between System and the Real World — แนวคิดโรงหลอมจริง
![Shot 07 Nielsen2 RefineryMetaphor](screenshots/Shot_07_Nielsen2_RefineryMetaphor.png)
เครื่องจักรทั้งสายพานเรียงตัวเป็นรูปตัว **U-Pad** ตามกระบวนการโลหะวิทยาในโลกจริง จาก Hopper ➔ ล้างน้ำ (`Washer`) ➔ เตาเผา (`Smelter`) ➔ แท่นตีขึ้นรูป (`Forge Press`) ➔ ชุบรูนน้ำแข็ง (`Cryo Infuser`) สู่จุดขายปลายทาง ช่วยให้เข้าใจโดยไม่ต้องท่องจำ

### 8) Nielsen #3: User Control and Freedom — เมนูหยุดเกมและอิสระในการจัดการเซฟ
![Shot 08 Nielsen3 PauseAndReturn](screenshots/Shot_08_Nielsen3_PauseAndReturn.png)
หน้าเมนู Pause (`PAUSED — SLOT 1`) เปิดโอกาสให้ผู้เล่นบันทึกเกมด้วยตนเอง (`SAVE GAME`), เปิดดูคู่มือ (`HELP [F1]`), รีเซ็ตค่าตั้งค่า (`RESET DEFAULTS`), กลับหน้าเมนู หรือใช้ลิ้นชัก `GRADER FAST-TRACK TOOLS` ได้อย่างอิสระโดยไม่หลุดกรอบหน้าต่าง

### 9) Nielsen #5: Error Prevention — หน้าต่างยืนยันก่อนทับหรือลบไฟล์เซฟ
![Shot 09 Nielsen5 ErrorPrevention](screenshots/Shot_09_Nielsen5_ErrorPrevention.png)
การกดเขียนทับ (`Overwrite`), ลบสล็อตเซฟ หรือทำ Prestige จะถูกคั่นด้วย **`ConfirmModalDialog`** สีเข้มขอบแดง/เหลืองถามย้ำทุกครั้ง ช่วยสกัดกั้นความเสียหายจากการคลิกพลาดได้ 100%

### 10) Nielsen #6 & #10: Recognition Rather Than Recall & Help — คู่มือลัด `[F1]`
![Shot 10 Nielsen6 HotbarObjective](screenshots/Shot_10_Nielsen6_HotbarObjective.png)
แทนที่จะบังคับให้ผู้เล่นจำสูตรลับหรือปุ่มคีย์ลัดทั้งหมด ระบบเปิดหน้า **`✦ CONTROLS & GAME GUIDE [F1]`** สรุปปุ่มควบคุม ลำดับโบนัส Staged Forge และระดับเกราะมอนสเตอร์ครบถ้วนในหน้าต่างเดียว

### 11) Fitts's Law — ขนาดเป้าหมายและพรีวิวปุ่มโหลดเกมที่ใช้งานบ่อย
![Shot 11 Fitts MenuShopTargets](screenshots/Shot_11_Fitts_MenuShopTargets.png)
ปุ่มสำคัญในหน้าเมนู (`CONTINUE SAVE` สีเขียวขนาดใหญ่พร้อมสรุปสถานะสล็อต 2 บรรทัด, `SAVE SLOTS / NEW GAME`, `CONTROLS & ACCESSIBILITY`) วางชิดขอบหน้าจอทางซ้ายเป็นกลุ่มขนาดใหญ่ ลดเวลาการเลื่อนเมาส์ (Index of Difficulty ต่ำ) ตามกฎของ Fitts

### 12) Hick's Law — การจำกัดตัวเลือกต่อหน้าใน Upgrade Shop
![Shot 12 Hicks Shop3Cards](screenshots/Shot_12_Hicks_Shop3Cards.png)
หน้าต่าง Upgrade Shop แบ่งเป็น 3 แท็บชัดเจน โดยแต่ละแท็บแสดงสินค้าสูงสุด **3 การ์ดหลัก** พร้อมราคา ผลลัพธ์ และสีปุ่มแสดงความพร้อมจ่ายเงิน (`เขียว` ซื้อได้ / `เทา-แดง` เงินไม่พอ) ลดภาระการตัดสินใจของสมอง (Decision Latency)

### 13) Gestalt Principles: Proximity & Common Region — การจัดระเบียบ 4-Corner HUD
![Shot 13 Gestalt HUDLayout](screenshots/Shot_13_Gestalt_HUDLayout.png)
ข้อมูล HUD ถูกจัดรวมกลุ่มตามหน้าที่ด้วยกรอบมุมสีทอง (Common Region) ไว้ชิดมุมจอทั้ง 4 ด้าน (เงิน/เควสต์ซ้ายบน, เข็มทิศกลางบน, เป้าหมาย/คีย์ขวาบน, กระเป๋า/Hotbar/Dash ด้านล่าง) ทำให้ผู้เล่นมองเห็นพื้นที่ 3 มิติได้เต็มที่ไม่มีสิ่งบดบังกลางจอ

### 14) Gestalt Principles: Figure-Ground & Contrast — ความชัดเจนในถ้ำมืด
![Shot 14 Gestalt CavernContrast](screenshots/Shot_14_Gestalt_CavernContrast.png)
ในฉาก `Crystal Cavern` ที่มีความสว่างต่ำ ระบบใช้แสงอุ่นจากไฟส่องสว่างและโทนสี Cyan-Magenta ของแท่งคริสตัลแยกตัวจากพื้นหลังหินสีน้ำเงินเข้ม ทำให้ผู้เล่นสังเกตจุดขุดและมอนสเตอร์ `Crystal Crawler` พร้อมแถบ HP ได้ทันที

### 15) Cognitive Load Theory — การปลดล็อกระบบทีละขั้นตามความก้าวหน้า
![Shot 15 CogLoad Progression3Scenes](screenshots/Shot_15_CogLoad_Progression3Scenes.png)
ลด Intrinsic Cognitive Load ด้วยการแยก `02_TrainingOutpost` (ภาพซ้ายบน) ให้เรียนรู้การขุดและสายพานสั้นๆ ก่อนเปิดเข้าสู่ `Frostspire Vault` (ขวาบน: เผชิญหน้าบอส `Ice Golem` พร้อม Weakpoint Alert) และ `Abyssal Magma Caldera` (ล่าง: ทางเดินสะพานและบอสขั้นสูง)

### 16) Game Accessibility: Colorblind Dual-Coding — สัญลักษณ์คู่สีในโหมด Build & HUD
![Shot 16 A11y ColorblindCompare](screenshots/Shot_16_A11y_ColorblindCompare.png)
ภาพเปรียบเทียบซ้าย (ปิดโหมดตาบอดสี) และขวา (เปิดโหมดตาบอดสี): เมื่อเปิดใช้งาน ระบบจะแทรกสัญลักษณ์ **`✓` / `✕`** หน้าเครื่องจักรทุกช่องบน Build Toolbar, สัญลักษณ์ **`○ ◆ ▲ ★ ✦`** บนเข็มทิศและชื่อแร่ ทำให้ผู้เล่นที่บกพร่องการมองเห็นสีแยกแยะความสามารถในการซื้อและความหายากได้แม่นยำ

### 17) Game Accessibility: Comfort & Customization — หน้าตั้งค่าที่ละเอียดและกู้คืนได้ทันที
![Shot 17 A11y SettingsPanel](screenshots/Shot_17_A11y_SettingsPanel.png)
หน้า `CONTROLS & ACCESSIBILITY` ให้อิสระผู้เล่นปรับความไวเมาส์ (`1.0x`), ระดับเสียงแบบ `%` (`70%` / `85%`), โหมดตาบอดสี, ลดอาการสั่นหน้าจอ (`Reduce Screen Shake & Head-Bob` ลด Motion Sickness), ปรับมุมมอง `FOV 60°–100°`, และมีปุ่ม **`RESET TO DEFAULTS`**

### 18) 60-30-10 Color Rule — สมดุลสีในโถงชัยชนะ Core Sanctuary
![Shot 18 ColorRule AbyssalCore](screenshots/Shot_18_ColorRule_AbyssalCore.png)
ฉาก `04_CoreSanctuary_Victory` คุมโทนสีตามกฎ **60-30-10**: พื้นหิน Obsidian-Lava มืด (`60%`) สร้างความสงบตา, โครงไม้และกรอบทอง (`30%`) กำหนดเส้นนำสายตาสู่แท่นกลาง, และแสงสี Magenta/Cyan (`10%`) ดึงดูดความสนใจไปยัง **Core Sanctuary Pillar** และแท่น Prestige

---

# บทที่ 4: ความโปร่งใสในการใช้ Generative AI (GenAI Transparency — 4%)

## 4.1 กรอบการทำงานและเครื่องมือที่ใช้ (Workflow & AI Stack Governance)

โครงงานนี้ประยุกต์ใช้แนวทาง **Agent-First + Human-in-the-Loop** โดยมนุษย์เป็นผู้กำหนดขอบเขตสถาปัตยกรรม ตรวจรับงานทีละเฟส ทดสอบเล่นจริง และอนุมัติสมดุลเกมก่อนปรับใช้ทุกครั้ง:

| บทบาท / กิจกรรม | เครื่องมือและโมเดล AI ที่ใช้ | การกำกับตรวจสอบโดยมนุษย์ (Human QC) |
| :--- | :--- | :--- |
| **วางแผนสถาปัตยกรรม & ตรวจสอบ UX/UI** | Google Antigravity IDE · **Gemini (Neon — High)** + Interactive `/grill-me` Protocol | อนุมัติ Master Plan V1–V3.1 ตรวจเอกสารรายวิชาและกำหนด Spec ตัวเลขสมดุลทั้งหมดด้วยตนเอง |
| **สร้างโค้ดระบบ C# & ประกอบฉาก Unity** | **Gemini (Hydrogen)** + `ai-game-developer` (`Unity-MCP 2.1.1`) | รัน `AuditAll4Scenes()` (`Issues=0`), `RunLivePlaythrough()` (`14/14` Walk + Ch.1–5 + Balance/HCI QA) |
| **สร้างโมเดล 3 มิติ Low-Poly (`74` ชิ้น)** | Python `bpy` script + **Blender `5.3.1`** (`scripts/blender/`) | ตรวจสอบจำนวนสามเหลี่ยม (`< 2,500 tris`), แก้ไขปลายหัว T6 Relic ที่กลับด้านจากการดูภาพเรนเดอร์จริง |
| **ผลิตคลังเสียง Real-Foley (`63` WAV + `4` OGG)** | `yt-dlp` + **FFmpeg** (`scripts/audio/build_audio_bank.py`) | คัดกรองตัดเสียง Minecraft ที่ไม่เข้าธีมออก และทดสอบเปิดครบทั้ง `28` Banks ใน Play Mode |
| **ถ่ายภาพหลักฐาน 18 ช็อตและจัดทำรายงาน** | `DeepCoreHciCapture.cs` + `read_file` Visual Inspection | มนุษย์/เอเจนต์ตรวจภาพจริงครบ 18 ไฟล์ พบบั๊กขอบ UI 2 จุด จึงแก้และ Build `.exe` ใหม่ก่อนสรุปผล |

> บันทึก Prompt, เครื่องมือ, ไฟล์ที่แก้ไข และผลการตรวจสอบย้อนกลับครบถ้วนทั้ง `#001`–`#034` จัดเก็บแยกไว้ใน [`docs/PROMPTS_AND_TOOLS_LOG.md`](PROMPTS_AND_TOOLS_LOG.md)

## 4.2 การป้องกันปัญหา Hallucination และมาตรฐานคุณภาพ

1. **อ้างอิงเวอร์ชันจริงก่อนเขียนโค้ด:** ตรวจสอบ `Unity 6000.7.1f1`, `Packages/manifest.json` (`URP 17.7.0`), และ API จากเอกสารจริงทุกครั้งแทนการเดาจากความจำ
2. **ห้ามรายงานผ่านโดยไม่รันทดสอบหลังแก้ไขล่าสุด:** ทุกครั้งที่แก้สคริปต์ C# (รวมถึงการแก้ UI Overlap ในรอบ Phase E) มีการรัน Compile ตรวจสอบ (`0 Errors`), `AuditAll4Scenes()` (`AuditTotalIssues=0`), และ Build **`Builds/Windows/DeepCoreTycoon.exe`** ซ้ำใหม่ทุกครั้ง
3. **ยืนยันภาพจริงจากดิสก์:** ภาพประกอบทั้ง 18 ภาพในบทที่ 3 ถูกบันทึกจากการรัน Play Mode จริงที่ความละเอียด `1920×1080` และตรวจสอบผ่านสายตาแล้วทุกไฟล์
