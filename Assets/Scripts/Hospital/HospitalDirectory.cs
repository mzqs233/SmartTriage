using System;
using System.Collections.Generic;
using UnityEngine;

namespace SmartTriage.Hospital
{
    [Serializable]
    public class HospitalRoomInfo
    {
        public string roomId;
        public int floor;              // 1..4
        public string roomNumber;      // e.g. "201室"
        public string departmentName;  // e.g. "心血管内科"
        public string wingZone;        // e.g. "2楼东区"
        public string routeHint;       // walking guidance from 1F entrance
        public Vector2 localPosXZ;     // room center on floor slab (X: -8..+8, Z: -4.5..+4.5)
        public Vector2 sizeXZ;         // width, depth of room box
        public string[] matchKeywords; // fuzzy match tokens from TriageEngine output

        public string FullLocationLabel => $"{floor}楼 {roomNumber}（{wingZone}）";
    }

    /// <summary>
    /// Virtual 4-story outpatient hospital directory mapping every triage department
    /// to an exact floor, room number, 3D architectural bay, and walking directions.
    /// </summary>
    public static class HospitalDirectory
    {
        private static List<HospitalRoomInfo> _rooms;
        public static List<HospitalRoomInfo> Rooms => _rooms ??= BuildRooms();

        // Standard 6-room architectural bay layout per floor:
        // North Wing (Z = +2.85): West (-5.2), Center (0.0), East (+5.2)
        // South Wing (Z = -2.85): West (-5.2), Center (0.0 -> Lobby/Elevator), East (+5.2)
        // Let's place 3 bays North (Z = +2.7) and 3 bays South (Z = -2.7), with Elevator core at (0, -0.1) and Corridor along Z = 0!
        // To keep central elevator shaft clear at (0, 0), the 6 rooms per floor sit cleanly at:
        //   Back-Left (-5.4, +2.8), Back-Mid (0.0, +2.8), Back-Right (+5.4, +2.8)
        //   Front-Left (-5.4, -2.8), Front-Right (+5.4, -2.8), Far-East/Side (+2.4, -2.8) -> even cleaner:
        //   6 symmetric bays on each floor:
        //   North Row (Z = +2.85): X = -5.4, 0.0, +5.4  (size 4.4 x 2.7)
        //   South Row (Z = -2.85): X = -5.4, -1.8 (wait: keep X=0 open for Entrance/Atrium!), so:
        //   Let's make building width 16m (-8..+8), depth 9m (-4.5..+4.5), central corridor Z in [-1.1, +1.1],
        //   Central Elevator Core at X = 0.0, Z = +3.1 (North-Center) on all 4 floors, and 1F Entrance at X = 0.0, Z = -4.5 (South-Center)!
        //   Then 6 completely symmetric clinic bays per floor (never blocking elevator or entrance!):
        //     East-South (+5.2, -2.75), East-Mid (+5.2, +2.75), Center-East (+2.2, -2.75) -> wait let's do 3 West + 3 East:
        //     X = -5.6 (West), -2.6 (Mid-West), +2.6 (Mid-East), +5.6 (East) -> 4 rooms South + 4 rooms North = up to 8 bays!
        //     Using 6 clean generous bays per floor:
        //       Bay 0 (东前): (+5.2, -2.6), size (4.2, 2.8)
        //       Bay 1 (东后): (+5.2, +2.6), size (4.2, 2.8)
        //       Bay 2 (中东): (+1.8, +2.6), size (2.4, 2.8) -> wait, let's make all 6 bays identical crisp 3.8 x 2.7m!
        //       North Row (Z = +2.75): X = -5.4, -1.8, +1.8, +5.4 -> if Elevator is at (0, 0) center? No, put Elevator at (-0.0, +3.1) or West/Center:
        //       Even cleaner! Elevator Shaft at X = 0.0, Z = 0.0? No, corridor is along Z = 0!
        //       Put Elevator Shaft at X = -7.2, Z = 0.0 (West Atrium Core) or X = 0.0, Z = +2.75 (North-Center Core)!
        //       With Elevator Core at (0.0, +2.8) and 1F Main Entrance at (0.0, -4.4):
        //         Bay A (东一): (+5.3, -2.7), 3.8 x 2.6
        //         Bay B (东二): (+5.3, +2.7), 3.8 x 2.6
        //         Bay C (中东): (+2.1, -2.7), 2.4 x 2.6 -> make building width 17m (-8.5..+8.5):
        //           South Row (Z = -2.75): X = +5.6 (A), +2.2 (C), -2.2 (D), -5.6 (F) — gap at X=0 is 2.0m wide Entrance Hall!
        //           North Row (Z = +2.75): X = +5.6 (B), -5.6 (E) — center X in [-2.0, +2.0] is Glass Elevator & Escalator Atrium!
        //       All 6 bays are spacious (3.0 x 2.6m), 100% symmetric, zero overlap with Entrance (0, -4.4) or Elevator (0, +2.75)!

        public static readonly Vector2 MainEntranceXZ = new Vector2(0f, -4.4f);
        public static readonly Vector2 ElevatorCoreXZ = new Vector2(0f, 2.6f);

        private static List<HospitalRoomInfo> BuildRooms()
        {
            var szWide = new Vector2(3.1f, 2.5f);
            var szMid = new Vector2(2.8f, 2.5f);

            return new List<HospitalRoomInfo>
            {
                // ================= 1F：急诊与综合大厅 =================
                new HospitalRoomInfo
                {
                    roomId = "101", floor = 1, roomNumber = "101室",
                    departmentName = "急诊科（胸痛/卒中中心）", wingZone = "1楼东翼急诊区",
                    routeHint = "进入1楼门诊大厅后立即右转，沿急诊绿色通道直行约15米即达101室（急诊抢救区）。",
                    localPosXZ = new Vector2(5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "急诊科", "胸痛中心", "卒中中心", "急诊" }
                },
                new HospitalRoomInfo
                {
                    roomId = "102", floor = 1, roomNumber = "102室",
                    departmentName = "急诊外科 / 急诊骨科", wingZone = "1楼东翼急诊外科区",
                    routeHint = "进入1楼大厅右转沿东侧走廊直行至东区后侧，即达102室急诊外科。",
                    localPosXZ = new Vector2(5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "急诊外科", "急诊骨科" }
                },
                new HospitalRoomInfo
                {
                    roomId = "103", floor = 1, roomNumber = "103室",
                    departmentName = "急诊内科", wingZone = "1楼中东急诊区",
                    routeHint = "进入1楼门诊大厅向右侧步行约8米即达103室急诊内科。",
                    localPosXZ = new Vector2(2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "急诊内科" }
                },
                new HospitalRoomInfo
                {
                    roomId = "105", floor = 1, roomNumber = "105室",
                    departmentName = "发热门诊 / 感染科（肝病门诊）", wingZone = "1楼西翼独立诊区",
                    routeHint = "进入1楼大厅左转沿西侧通道直行至西北独立区，即达105室。",
                    localPosXZ = new Vector2(-5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "发热门诊", "感染科", "肝病" }
                },
                new HospitalRoomInfo
                {
                    roomId = "106", floor = 1, roomNumber = "106室",
                    departmentName = "全科医学科 / 导医分诊台", wingZone = "1楼中西大厅",
                    routeHint = "进入1楼门诊大厅左侧即达106室全科医学科与导医台。",
                    localPosXZ = new Vector2(-2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "全科", "导医" }
                },
                new HospitalRoomInfo
                {
                    roomId = "108", floor = 1, roomNumber = "108室",
                    departmentName = "康复医学科 / 疼痛科", wingZone = "1楼西南康复区",
                    routeHint = "进入1楼大厅左转前行约18米，西南侧即达108室康复与疼痛门诊。",
                    localPosXZ = new Vector2(-5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "康复", "疼痛科" }
                },

                // ================= 2F：内科诊疗中心 =================
                new HospitalRoomInfo
                {
                    roomId = "201", floor = 2, roomNumber = "201室",
                    departmentName = "心血管内科", wingZone = "2楼东区",
                    routeHint = "从1楼大厅乘中央电梯至2楼，出电梯向右前方步行约16米即达201室心血管内科。",
                    localPosXZ = new Vector2(5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "心血管", "高血压" }
                },
                new HospitalRoomInfo
                {
                    roomId = "202", floor = 2, roomNumber = "202室",
                    departmentName = "呼吸与危重症医学科", wingZone = "2楼东北区",
                    routeHint = "乘中央电梯至2楼，出电梯右转沿北侧走廊前行约15米即达202室呼吸内科。",
                    localPosXZ = new Vector2(5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "呼吸" }
                },
                new HospitalRoomInfo
                {
                    roomId = "203", floor = 2, roomNumber = "203室",
                    departmentName = "消化内科 / 肠道门诊", wingZone = "2楼中东区",
                    routeHint = "乘中央电梯至2楼，出电梯向南侧偏东步行约8米即达203室消化内科。",
                    localPosXZ = new Vector2(2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "消化", "肠道" }
                },
                new HospitalRoomInfo
                {
                    roomId = "205", floor = 2, roomNumber = "205室",
                    departmentName = "神经内科", wingZone = "2楼中西区",
                    routeHint = "乘中央电梯至2楼，出电梯向南侧偏西步行约8米即达205室神经内科。",
                    localPosXZ = new Vector2(-2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "神经内科" }
                },
                new HospitalRoomInfo
                {
                    roomId = "206", floor = 2, roomNumber = "206室",
                    departmentName = "肾内科", wingZone = "2楼西南区",
                    routeHint = "乘中央电梯至2楼，出电梯左转沿南侧走廊前行约16米即达206室肾内科。",
                    localPosXZ = new Vector2(-5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "肾内科" }
                },
                new HospitalRoomInfo
                {
                    roomId = "208", floor = 2, roomNumber = "208室",
                    departmentName = "内分泌科 / 风湿免疫科", wingZone = "2楼西北区",
                    routeHint = "乘中央电梯至2楼，出电梯左转沿北侧走廊前行约15米即达208室。",
                    localPosXZ = new Vector2(-5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "内分泌", "风湿", "免疫" }
                },

                // ================= 3F：外科与骨科中心 =================
                new HospitalRoomInfo
                {
                    roomId = "301", floor = 3, roomNumber = "301室",
                    departmentName = "胸外科 / 心脏外科", wingZone = "3楼东区",
                    routeHint = "乘中央电梯至3楼，出电梯右转至东南区即达301室胸心外科。",
                    localPosXZ = new Vector2(5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "胸外科", "心脏外科", "心外科" }
                },
                new HospitalRoomInfo
                {
                    roomId = "302", floor = 3, roomNumber = "302室",
                    departmentName = "肝胆外科", wingZone = "3楼东北区",
                    routeHint = "乘中央电梯至3楼，出电梯右转沿北侧走廊前行即达302室肝胆外科。",
                    localPosXZ = new Vector2(5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "肝胆" }
                },
                new HospitalRoomInfo
                {
                    roomId = "303", floor = 3, roomNumber = "303室",
                    departmentName = "普通外科（胃肠/乳腺/疝外科）", wingZone = "3楼中东区",
                    routeHint = "乘中央电梯至3楼，出电梯南行偏东即达303室普通外科与胃肠/乳腺专病诊室。",
                    localPosXZ = new Vector2(2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "普外科", "普通外科", "胃肠", "乳腺", "疝", "肛肠" }
                },
                new HospitalRoomInfo
                {
                    roomId = "305", floor = 3, roomNumber = "305室",
                    departmentName = "骨科（脊柱/关节/创伤/手足外科）", wingZone = "3楼中西区",
                    routeHint = "乘中央电梯至3楼，出电梯南行偏西即达305室骨科诊疗中心。",
                    localPosXZ = new Vector2(-2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "骨科", "脊柱", "关节", "创伤", "手外科", "足踝" }
                },
                new HospitalRoomInfo
                {
                    roomId = "306", floor = 3, roomNumber = "306室",
                    departmentName = "运动医学科", wingZone = "3楼西南区",
                    routeHint = "乘中央电梯至3楼，出电梯左转沿南侧走廊前行约16米即达306室运动医学科。",
                    localPosXZ = new Vector2(-5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "运动医学" }
                },
                new HospitalRoomInfo
                {
                    roomId = "308", floor = 3, roomNumber = "308室",
                    departmentName = "泌尿外科 / 血管外科 / 神经外科", wingZone = "3楼西北区",
                    routeHint = "乘中央电梯至3楼，出电梯左转沿北侧走廊前行约15米即达308室。",
                    localPosXZ = new Vector2(-5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "泌尿", "血管外科", "神经外科" }
                },

                // ================= 4F：五官、皮肤与专科中心 =================
                new HospitalRoomInfo
                {
                    roomId = "401", floor = 4, roomNumber = "401室",
                    departmentName = "眼科", wingZone = "4楼东区",
                    routeHint = "乘中央电梯至4楼，出电梯右转至东南区即达401室眼科中心。",
                    localPosXZ = new Vector2(5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "眼科" }
                },
                new HospitalRoomInfo
                {
                    roomId = "402", floor = 4, roomNumber = "402室",
                    departmentName = "耳鼻咽喉头颈外科", wingZone = "4楼东北区",
                    routeHint = "乘中央电梯至4楼，出电梯右转沿北侧走廊前行即达402室耳鼻咽喉头颈外科。",
                    localPosXZ = new Vector2(5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "耳鼻咽喉", "头颈", "甲状腺" }
                },
                new HospitalRoomInfo
                {
                    roomId = "403", floor = 4, roomNumber = "403室",
                    departmentName = "口腔科 / 口腔颌面外科", wingZone = "4楼中东区",
                    routeHint = "乘中央电梯至4楼，出电梯南行偏东即达403室口腔诊疗中心。",
                    localPosXZ = new Vector2(2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "口腔" }
                },
                new HospitalRoomInfo
                {
                    roomId = "405", floor = 4, roomNumber = "405室",
                    departmentName = "皮肤科 / 变态反应科", wingZone = "4楼中西区",
                    routeHint = "乘中央电梯至4楼，出电梯南行偏西即达405室皮肤与过敏专科。",
                    localPosXZ = new Vector2(-2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "皮肤", "变态反应", "整形" }
                },
                new HospitalRoomInfo
                {
                    roomId = "406", floor = 4, roomNumber = "406室",
                    departmentName = "妇科 / 男科中心", wingZone = "4楼西南区",
                    routeHint = "乘中央电梯至4楼，出电梯左转沿南侧走廊前行即达406室。",
                    localPosXZ = new Vector2(-5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "妇科", "妇产", "男科" }
                },
                new HospitalRoomInfo
                {
                    roomId = "408", floor = 4, roomNumber = "408室",
                    departmentName = "精神心理科 / 血液内科", wingZone = "4楼西北区",
                    routeHint = "乘中央电梯至4楼，出电梯左转沿北侧走廊前行即达408室。",
                    localPosXZ = new Vector2(-5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "精神", "心理", "血液" }
                }
            };
        }

        /// <summary>
        /// Resolves any TriageEngine department string (including compound emergency labels) to its exact HospitalRoomInfo.
        /// </summary>
        public static HospitalRoomInfo FindRoomForDepartment(string departmentQuery)
        {
            if (string.IsNullOrWhiteSpace(departmentQuery))
                return Rooms.Find(r => r.roomId == "106") ?? Rooms[0];

            string q = departmentQuery.Trim();

            // Prioritize specific matches (longer keywords first so "急诊外科" beats "急诊", "神经外科" beats "外科")
            HospitalRoomInfo best = null;
            int bestScore = -1;

            foreach (var room in Rooms)
            {
                if (room.matchKeywords == null) continue;
                foreach (var kw in room.matchKeywords)
                {
                    if (string.IsNullOrEmpty(kw)) continue;
                    if (q.Contains(kw, StringComparison.OrdinalIgnoreCase))
                    {
                        int score = kw.Length * 10;
                        // Bonus if keyword matches at start of query (primary dept in "A / B")
                        int idx = q.IndexOf(kw, StringComparison.OrdinalIgnoreCase);
                        if (idx == 0) score += 20;
                        else if (idx < 5) score += 8;

                        if (score > bestScore)
                        {
                            bestScore = score;
                            best = room;
                        }
                    }
                }
            }

            return best ?? Rooms.Find(r => r.roomId == "106") ?? Rooms[0];
        }
    }
}
