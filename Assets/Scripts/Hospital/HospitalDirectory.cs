using System;
using System.Collections.Generic;
using SmartTriage.Core;
using UnityEngine;

namespace SmartTriage.Hospital
{
    [Serializable]
    public class HospitalRoomInfo
    {
        public string roomId;
        public int floor;              // 1..4
        public string roomNumber;      // e.g. "201室"
        public string roomNumberEn;    // e.g. "Rm 201"
        public string departmentName;  // e.g. "心血管内科"
        public string departmentNameEn;// e.g. "Cardiology"
        public string wingZone;        // e.g. "2楼东区"
        public string wingZoneEn;      // e.g. "2F East Wing"
        public string routeHint;       // concise arrow walking guidance
        public string routeHintEn;     // concise EN walking guidance
        public Vector2 localPosXZ;     // room center on floor slab (X: -8..+8, Z: -4.5..+4.5)
        public Vector2 sizeXZ;         // width, depth of room box
        public string[] matchKeywords; // fuzzy match tokens from TriageEngine output

        public string LocalizedRoomNumber => AppLocalization.IsEnglish && !string.IsNullOrEmpty(roomNumberEn) ? roomNumberEn : roomNumber;
        public string LocalizedDepartmentName => AppLocalization.IsEnglish && !string.IsNullOrEmpty(departmentNameEn) ? departmentNameEn : departmentName;
        public string LocalizedWingZone => AppLocalization.IsEnglish && !string.IsNullOrEmpty(wingZoneEn) ? wingZoneEn : wingZone;
        public string LocalizedRouteHint => AppLocalization.IsEnglish && !string.IsNullOrEmpty(routeHintEn) ? routeHintEn : routeHint;
        public string LocalizedFloorRoom => AppLocalization.IsEnglish ? $"{floor}F · {LocalizedRoomNumber}" : $"{floor}楼 · {roomNumber}";
        public string FullLocationLabel => AppLocalization.IsEnglish
            ? $"{floor}F {LocalizedRoomNumber} ({LocalizedWingZone})"
            : $"{floor}楼 {roomNumber}（{wingZone}）";
    }

    /// <summary>
    /// Virtual 4-story outpatient hospital directory mapping every triage department
    /// to an exact floor, room number, 3D architectural bay, and concise bilingual directions.
    /// </summary>
    public static class HospitalDirectory
    {
        private static List<HospitalRoomInfo> _rooms;
        public static List<HospitalRoomInfo> Rooms => _rooms ??= BuildRooms();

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
                    roomId = "101", floor = 1, roomNumber = "101室", roomNumberEn = "Rm 101",
                    departmentName = "急诊科（胸痛/卒中中心）", departmentNameEn = "Emergency (Chest Pain / Stroke)",
                    wingZone = "1楼东翼急诊区", wingZoneEn = "1F East ER Wing",
                    routeHint = "1F大厅 → 右转绿色通道直行15m → 101室",
                    routeHintEn = "1F Lobby → Right (ER Green Lane) 15m → Rm 101",
                    localPosXZ = new Vector2(5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "急诊科", "胸痛中心", "卒中中心", "急诊", "Emergency", "ER" }
                },
                new HospitalRoomInfo
                {
                    roomId = "102", floor = 1, roomNumber = "102室", roomNumberEn = "Rm 102",
                    departmentName = "急诊外科 / 急诊骨科", departmentNameEn = "Surgical ER / Ortho ER",
                    wingZone = "1楼东翼急诊外科区", wingZoneEn = "1F East Surgical ER",
                    routeHint = "1F大厅 → 右转至东侧后区 → 102室",
                    routeHintEn = "1F Lobby → Right to East Rear → Rm 102",
                    localPosXZ = new Vector2(5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "急诊外科", "急诊骨科", "Surgical ER", "Orthopedic ER", "Ortho ER" }
                },
                new HospitalRoomInfo
                {
                    roomId = "103", floor = 1, roomNumber = "103室", roomNumberEn = "Rm 103",
                    departmentName = "急诊内科", departmentNameEn = "Internal Medicine ER",
                    wingZone = "1楼中东急诊区", wingZoneEn = "1F Mid-East ER",
                    routeHint = "1F大厅 → 右行8m → 103室",
                    routeHintEn = "1F Lobby → Right 8m → Rm 103",
                    localPosXZ = new Vector2(2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "急诊内科", "Internal Medicine ER" }
                },
                new HospitalRoomInfo
                {
                    roomId = "105", floor = 1, roomNumber = "105室", roomNumberEn = "Rm 105",
                    departmentName = "发热门诊 / 感染科（肝病门诊）", departmentNameEn = "Fever / Infectious Disease",
                    wingZone = "1楼西翼独立诊区", wingZoneEn = "1F West Isolation Wing",
                    routeHint = "1F大厅 → 左转至西北独立区 → 105室",
                    routeHintEn = "1F Lobby → Left to NW Wing → Rm 105",
                    localPosXZ = new Vector2(-5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "发热门诊", "感染科", "肝病", "Fever", "Infectious", "Hepatology" }
                },
                new HospitalRoomInfo
                {
                    roomId = "106", floor = 1, roomNumber = "106室", roomNumberEn = "Rm 106",
                    departmentName = "全科医学科 / 导医分诊台", departmentNameEn = "General Medicine / Triage",
                    wingZone = "1楼中西大厅", wingZoneEn = "1F Mid-West Lobby",
                    routeHint = "1F大厅 → 左侧服务台旁 → 106室",
                    routeHintEn = "1F Lobby → Left beside Reception → Rm 106",
                    localPosXZ = new Vector2(-2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "全科", "导医", "General Medicine", "Triage" }
                },
                new HospitalRoomInfo
                {
                    roomId = "108", floor = 1, roomNumber = "108室", roomNumberEn = "Rm 108",
                    departmentName = "康复医学科 / 疼痛科", departmentNameEn = "Rehabilitation / Pain Clinic",
                    wingZone = "1楼西南康复区", wingZoneEn = "1F SW Rehab Wing",
                    routeHint = "1F大厅 → 左转直行18m（西南角）→ 108室",
                    routeHintEn = "1F Lobby → Left 18m (SW Corner) → Rm 108",
                    localPosXZ = new Vector2(-5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "康复", "疼痛科", "Rehab", "Pain" }
                },

                // ================= 2F：内科诊疗中心 =================
                new HospitalRoomInfo
                {
                    roomId = "201", floor = 2, roomNumber = "201室", roomNumberEn = "Rm 201",
                    departmentName = "心血管内科", departmentNameEn = "Cardiology",
                    wingZone = "2楼东区", wingZoneEn = "2F East Wing",
                    routeHint = "1F大厅 → 中央电梯至2F → 右前方16m → 201室",
                    routeHintEn = "1F Lobby → Central Elevator to 2F → Right 16m → Rm 201",
                    localPosXZ = new Vector2(5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "心血管", "高血压", "Cardiology", "Hypertension" }
                },
                new HospitalRoomInfo
                {
                    roomId = "202", floor = 2, roomNumber = "202室", roomNumberEn = "Rm 202",
                    departmentName = "呼吸与危重症医学科", departmentNameEn = "Pulmonology",
                    wingZone = "2楼东北区", wingZoneEn = "2F NE Wing",
                    routeHint = "1F大厅 → 中央电梯至2F → 右转北廊15m → 202室",
                    routeHintEn = "1F Lobby → Elevator to 2F → Right, N Hall 15m → Rm 202",
                    localPosXZ = new Vector2(5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "呼吸", "Pulmonology" }
                },
                new HospitalRoomInfo
                {
                    roomId = "203", floor = 2, roomNumber = "203室", roomNumberEn = "Rm 203",
                    departmentName = "消化内科 / 肠道门诊", departmentNameEn = "Gastroenterology",
                    wingZone = "2楼中东区", wingZoneEn = "2F Mid-East Wing",
                    routeHint = "1F大厅 → 中央电梯至2F → 南偏东8m → 203室",
                    routeHintEn = "1F Lobby → Elevator to 2F → SE 8m → Rm 203",
                    localPosXZ = new Vector2(2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "消化", "肠道", "Gastroenterology", "GI / Enteric" }
                },
                new HospitalRoomInfo
                {
                    roomId = "205", floor = 2, roomNumber = "205室", roomNumberEn = "Rm 205",
                    departmentName = "神经内科", departmentNameEn = "Neurology",
                    wingZone = "2楼中西区", wingZoneEn = "2F Mid-West Wing",
                    routeHint = "1F大厅 → 中央电梯至2F → 南偏西8m → 205室",
                    routeHintEn = "1F Lobby → Elevator to 2F → SW 8m → Rm 205",
                    localPosXZ = new Vector2(-2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "神经内科", "Neurology" }
                },
                new HospitalRoomInfo
                {
                    roomId = "206", floor = 2, roomNumber = "206室", roomNumberEn = "Rm 206",
                    departmentName = "肾内科", departmentNameEn = "Nephrology",
                    wingZone = "2楼西南区", wingZoneEn = "2F SW Wing",
                    routeHint = "1F大厅 → 中央电梯至2F → 左转南廊16m → 206室",
                    routeHintEn = "1F Lobby → Elevator to 2F → Left, S Hall 16m → Rm 206",
                    localPosXZ = new Vector2(-5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "肾内科", "Nephrology" }
                },
                new HospitalRoomInfo
                {
                    roomId = "208", floor = 2, roomNumber = "208室", roomNumberEn = "Rm 208",
                    departmentName = "内分泌科 / 风湿免疫科", departmentNameEn = "Endocrinology / Rheumatology",
                    wingZone = "2楼西北区", wingZoneEn = "2F NW Wing",
                    routeHint = "1F大厅 → 中央电梯至2F → 左转北廊15m → 208室",
                    routeHintEn = "1F Lobby → Elevator to 2F → Left, N Hall 15m → Rm 208",
                    localPosXZ = new Vector2(-5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "内分泌", "风湿", "免疫", "Endocrinology", "Rheumatology" }
                },

                // ================= 3F：外科与骨科中心 =================
                new HospitalRoomInfo
                {
                    roomId = "301", floor = 3, roomNumber = "301室", roomNumberEn = "Rm 301",
                    departmentName = "胸外科 / 心脏外科", departmentNameEn = "Thoracic / Cardiac Surgery",
                    wingZone = "3楼东区", wingZoneEn = "3F East Wing",
                    routeHint = "1F大厅 → 中央电梯至3F → 右转东南区 → 301室",
                    routeHintEn = "1F Lobby → Elevator to 3F → Right, SE Wing → Rm 301",
                    localPosXZ = new Vector2(5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "胸外科", "心脏外科", "心外科", "Thoracic", "Cardiac Surgery" }
                },
                new HospitalRoomInfo
                {
                    roomId = "302", floor = 3, roomNumber = "302室", roomNumberEn = "Rm 302",
                    departmentName = "肝胆外科", departmentNameEn = "Hepatobiliary Surgery",
                    wingZone = "3楼东北区", wingZoneEn = "3F NE Wing",
                    routeHint = "1F大厅 → 中央电梯至3F → 右转北廊 → 302室",
                    routeHintEn = "1F Lobby → Elevator to 3F → Right, N Hall → Rm 302",
                    localPosXZ = new Vector2(5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "肝胆", "Hepatobiliary" }
                },
                new HospitalRoomInfo
                {
                    roomId = "303", floor = 3, roomNumber = "303室", roomNumberEn = "Rm 303",
                    departmentName = "普通外科（胃肠/乳腺/疝外科）", departmentNameEn = "General Surgery (GI / Breast)",
                    wingZone = "3楼中东区", wingZoneEn = "3F Mid-East Wing",
                    routeHint = "1F大厅 → 中央电梯至3F → 南偏东8m → 303室",
                    routeHintEn = "1F Lobby → Elevator to 3F → SE 8m → Rm 303",
                    localPosXZ = new Vector2(2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "普外科", "普通外科", "胃肠", "乳腺", "疝", "肛肠", "General Surgery", "Breast", "GI Surgery", "Proctology" }
                },
                new HospitalRoomInfo
                {
                    roomId = "305", floor = 3, roomNumber = "305室", roomNumberEn = "Rm 305",
                    departmentName = "骨科（脊柱/关节/创伤/手足外科）", departmentNameEn = "Orthopedics (Spine / Joint / Trauma)",
                    wingZone = "3楼中西区", wingZoneEn = "3F Mid-West Wing",
                    routeHint = "1F大厅 → 中央电梯至3F → 南偏西8m → 305室",
                    routeHintEn = "1F Lobby → Elevator to 3F → SW 8m → Rm 305",
                    localPosXZ = new Vector2(-2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "骨科", "脊柱", "关节", "创伤", "手外科", "足踝", "Orthopedics", "Spine", "Joint", "Hand", "Foot" }
                },
                new HospitalRoomInfo
                {
                    roomId = "306", floor = 3, roomNumber = "306室", roomNumberEn = "Rm 306",
                    departmentName = "运动医学科", departmentNameEn = "Sports Medicine",
                    wingZone = "3楼西南区", wingZoneEn = "3F SW Wing",
                    routeHint = "1F大厅 → 中央电梯至3F → 左转南廊16m → 306室",
                    routeHintEn = "1F Lobby → Elevator to 3F → Left, S Hall 16m → Rm 306",
                    localPosXZ = new Vector2(-5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "运动医学", "Sports Medicine" }
                },
                new HospitalRoomInfo
                {
                    roomId = "308", floor = 3, roomNumber = "308室", roomNumberEn = "Rm 308",
                    departmentName = "泌尿外科 / 血管外科 / 神经外科", departmentNameEn = "Urology / Vascular / Neurosurgery",
                    wingZone = "3楼西北区", wingZoneEn = "3F NW Wing",
                    routeHint = "1F大厅 → 中央电梯至3F → 左转北廊15m → 308室",
                    routeHintEn = "1F Lobby → Elevator to 3F → Left, N Hall 15m → Rm 308",
                    localPosXZ = new Vector2(-5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "泌尿", "血管外科", "神经外科", "Urology", "Vascular", "Neurosurgery" }
                },

                // ================= 4F：五官、皮肤与专科中心 =================
                new HospitalRoomInfo
                {
                    roomId = "401", floor = 4, roomNumber = "401室", roomNumberEn = "Rm 401",
                    departmentName = "眼科", departmentNameEn = "Ophthalmology",
                    wingZone = "4楼东区", wingZoneEn = "4F East Wing",
                    routeHint = "1F大厅 → 中央电梯至4F → 右转东南区 → 401室",
                    routeHintEn = "1F Lobby → Elevator to 4F → Right, SE Wing → Rm 401",
                    localPosXZ = new Vector2(5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "眼科", "Ophthalmology" }
                },
                new HospitalRoomInfo
                {
                    roomId = "402", floor = 4, roomNumber = "402室", roomNumberEn = "Rm 402",
                    departmentName = "耳鼻咽喉头颈外科", departmentNameEn = "ENT / Head & Neck",
                    wingZone = "4楼东北区", wingZoneEn = "4F NE Wing",
                    routeHint = "1F大厅 → 中央电梯至4F → 右转北廊 → 402室",
                    routeHintEn = "1F Lobby → Elevator to 4F → Right, N Hall → Rm 402",
                    localPosXZ = new Vector2(5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "耳鼻咽喉", "头颈", "甲状腺", "ENT", "Thyroid" }
                },
                new HospitalRoomInfo
                {
                    roomId = "403", floor = 4, roomNumber = "403室", roomNumberEn = "Rm 403",
                    departmentName = "口腔科 / 口腔颌面外科", departmentNameEn = "Dentistry / Oral Surgery",
                    wingZone = "4楼中东区", wingZoneEn = "4F Mid-East Wing",
                    routeHint = "1F大厅 → 中央电梯至4F → 南偏东8m → 403室",
                    routeHintEn = "1F Lobby → Elevator to 4F → SE 8m → Rm 403",
                    localPosXZ = new Vector2(2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "口腔", "Dentistry", "Oral" }
                },
                new HospitalRoomInfo
                {
                    roomId = "405", floor = 4, roomNumber = "405室", roomNumberEn = "Rm 405",
                    departmentName = "皮肤科 / 变态反应科", departmentNameEn = "Dermatology / Allergy",
                    wingZone = "4楼中西区", wingZoneEn = "4F Mid-West Wing",
                    routeHint = "1F大厅 → 中央电梯至4F → 南偏西8m → 405室",
                    routeHintEn = "1F Lobby → Elevator to 4F → SW 8m → Rm 405",
                    localPosXZ = new Vector2(-2.3f, -2.7f), sizeXZ = szMid,
                    matchKeywords = new[] { "皮肤", "变态反应", "整形", "Dermatology", "Allergy", "Plastic" }
                },
                new HospitalRoomInfo
                {
                    roomId = "406", floor = 4, roomNumber = "406室", roomNumberEn = "Rm 406",
                    departmentName = "妇科 / 男科中心", departmentNameEn = "Gynecology / Andrology",
                    wingZone = "4楼西南区", wingZoneEn = "4F SW Wing",
                    routeHint = "1F大厅 → 中央电梯至4F → 左转南廊 → 406室",
                    routeHintEn = "1F Lobby → Elevator to 4F → Left, S Hall → Rm 406",
                    localPosXZ = new Vector2(-5.6f, -2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "妇科", "妇产", "男科", "Gynecology", "OB/GYN", "Andrology" }
                },
                new HospitalRoomInfo
                {
                    roomId = "408", floor = 4, roomNumber = "408室", roomNumberEn = "Rm 408",
                    departmentName = "精神心理科 / 血液内科", departmentNameEn = "Psychiatry / Hematology",
                    wingZone = "4楼西北区", wingZoneEn = "4F NW Wing",
                    routeHint = "1F大厅 → 中央电梯至4F → 左转北廊 → 408室",
                    routeHintEn = "1F Lobby → Elevator to 4F → Left, N Hall → Rm 408",
                    localPosXZ = new Vector2(-5.6f, 2.7f), sizeXZ = szWide,
                    matchKeywords = new[] { "精神", "心理", "血液", "Psychiatry", "Hematology" }
                }
            };
        }

        public static HospitalRoomInfo FindRoomForDepartment(string departmentQuery)
        {
            if (string.IsNullOrWhiteSpace(departmentQuery))
                return Rooms.Find(r => r.roomId == "106") ?? Rooms[0];

            string q = departmentQuery.Trim();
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
