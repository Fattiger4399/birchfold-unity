// Gazetteers, dialogue graphs and POI contracts for both chapters. Positions and heights use the compiled 01_data terrain.
const Chapters = [
  {
    "name": "桦坡村与冬牧林",
    "light": "初秋 · 傍晚（西南坡田与白桦林吃暖金斜阳，东北云杉夹沟入冷绿深影，裂岩洼以深李紫色与低雾做冷暖对冲）",
    "size": [
      500.0,
      325.0
    ],
    "sites": [
      {
        "site_id": "01",
        "name": "共用农院",
        "zone_label": "01 / 06 · 西南暖坡",
        "blender_xy": [
          174.0,
          56.0
        ],
        "sightline_rule": "望教堂",
        "no_spawn_safe_zone": true,
        "environment_narrative": "初秋傍晚的斜阳把西南坡田与灰木屋脊染成陈旧的暖金色。穿过仅容一头牛通行的窄巷，西坡陡顶木教堂的十字木尖稳稳压在视野左上角，像是村庄最古老的指北针。可院里的农户并没有往教堂跑——门廊下只有急促的脚步、散落的干草与从东院断续传来的牛铃和怒喊。",
        "field_note_summary": "看教堂认方向，跟牛群的动静找委托；院口留着村民备下的守门人补给篮（R1）。",
        "linked_clues": [
          "R1"
        ],
        "linked_npcs": [
          "hero.protagonist",
          "ally.spirit_warden",
          "npc.herbalist"
        ],
        "elevation": 18
      },
      {
        "site_id": "02",
        "name": "牲口院",
        "zone_label": "02 / 06 · 村东低地",
        "blender_xy": [
          313.5,
          64.5
        ],
        "sightline_rule": "清浊双桶与引水木嘴望牧门",
        "no_spawn_safe_zone": true,
        "environment_narrative": "村东低地紧贴东溪下游，泥地被焦躁的蹄印踩得稀烂。小母牛喘着粗气反复顶撞空木槽，木栏边还留着牧人拉门时蹭落的布条与血点。两只容器正落在同一视线里：屋檐下接着天水的橡木桶清亮见底；而东侧承接山溪的引水木槽底部却结出一圈泛着油光的紫黑硬壳。顺着湿漉漉的引水木嘴抬头北望，视线正好切向通往桦林的牧门。",
        "field_note_summary": "双水同框对比排除天降瘟疫，将污染源头精准锁定到东溪上游；东院发狂事件属剧情叙事，不设刷怪。",
        "linked_clues": [
          "02A",
          "02B"
        ],
        "linked_npcs": [
          "npc.herbalist"
        ],
        "elevation": 18
      },
      {
        "site_id": "03",
        "name": "桦林牧门",
        "zone_label": "03 / 06 · 桦林边缘",
        "blender_xy": [
          246.5,
          120.5
        ],
        "sightline_rule": "断墙与高低岔路",
        "no_spawn_safe_radius_meters": 8.0,
        "environment_narrative": "村边垒着苔藓的低石墙到这里豁然断开，两根被牛角磨亮的桦木门柱立在黄叶飘落的林缘。门柱上刻着牧人沿用了几十年的方向刻痕：右侧低路直下饮水滩，泥地上印着凌乱牛蹄与倒伏的水草；左侧干燥的驮道则蜿蜒爬向山腰冬草棚，从棚后高台能把整条东溪夹沟的走向看得一清二楚。",
        "field_note_summary": "并非一真一假的陷阱岔路：低路给水线实证与近道（有 M1/M2 风险），高路给高空视野、绕行安全与 R3 留粮。",
        "linked_clues": [
          "03"
        ],
        "linked_zones": [
          "R2",
          "R3",
          "M1"
        ],
        "elevation": 31
      },
      {
        "site_id": "04",
        "name": "湿石缺口",
        "zone_label": "04 / 06 · 云杉夹沟",
        "blender_xy": [
          369.5,
          185.5
        ],
        "sightline_rule": "卷边水草与伏流石隙",
        "no_spawn_safe_radius_meters": 8.0,
        "environment_narrative": "一脚踏进东北云杉夹沟，暖金夕阳便被浓密针叶切碎，林间骤然发冷。东溪在这里钻入乱石堆化作暗流，沿岸小径被迫中断。但缺口两侧的水草叶缘全部诡异地向内卷曲，潮湿的石根处凝着与村东木槽如出一辙的紫黑硬壳。俯身穿过湿冷的石缝，潺潺水声在前方更深的树影里重新响起。",
        "field_note_summary": "无色彩依赖的环境导引站：借卷边水草、紫黑石壳与伏流水声锁定裂岩洼方向，同时是草棚高路支线的汇合点。",
        "linked_clues": [
          "04_proposed"
        ],
        "linked_zones": [
          "M2"
        ],
        "elevation": 38
      },
      {
        "site_id": "05",
        "name": "裂岩洼",
        "zone_label": "05 / 06 · 深林污染源",
        "blender_xy": [
          402.0,
          259.0
        ],
        "sightline_rule": "上清下紫岩台魔力碎片",
        "no_spawn_safe_radius_meters": 15.0,
        "environment_narrative": "裂岩洼深深嵌在东北老林的折沟底部，低雾浮在湿滑的石阶上，四周杉针与林床已彻底染成沉郁的深李紫色。这里没有邪教祭坛，也没有华丽的法阵——上方陡峭岩壁的泉眼依旧滴落清冽山泉；唯有当水流跌落下方岩台、冲过那枚死死楔在紫黑裂纹里的异质魔力碎片时，溪水才瞬间浊化成浓稠暗紫，一路流向桦坡村。",
        "field_note_summary": "不设俗套祭坛与强制净化演出，让玩家用双眼亲证“哪一段水出了问题”，并留存是否采样（R4）与如何处置碎片的抉择。",
        "linked_clues": [
          "05"
        ],
        "linked_zones": [
          "M3",
          "R4"
        ],
        "elevation": 45
      },
      {
        "site_id": "06",
        "name": "教堂后坡",
        "zone_label": "06 / 06 · 西侧山肩",
        "blender_xy": [
          123.0,
          135.0
        ],
        "sightline_rule": "教堂后坡俯瞰全村水线",
        "no_spawn_safe_zone": true,
        "environment_narrative": "从岩脊转上牧人旧驮道，风声重新变得干燥清爽。顺坡抵达陡顶木教堂后侧的矮石墓墙时，暮色正沉在山谷里。越过黑瓦教堂尖顶向东南俯瞰：东北深林那块深李紫斑、沿沟渐淡的东溪、村东受污的牲口院，以及西侧依然保留着麦秆本色的三簇农院，第一次完整落进同一幅画面——同一座村庄，第二次看见。",
        "field_note_summary": "地理与叙事双回收视点（PLATE 02 概念图对应机位），直接衔接推开 church_01 教堂木门的终章对质。",
        "linked_clues": [
          "06_proposed"
        ],
        "linked_interiors": [
          "church_01"
        ],
        "elevation": 37
      }
    ],
    "clues": [
      {
        "clue_id": "R1",
        "title": "守门人补给篮",
        "site_id": "01",
        "locked": true,
        "scene_object": "03_Dioramas/POI_01/POI01_R1_Supply_Basket",
        "unity_mvp_text": "守门人把干粮和引火木分成了几份。篮底的纸条写着：先看檐下收的雨水，再看引溪水的木槽。",
        "polished_text": "农院门廊下放着一只编织结实的柳条篮，里面分装了洁净绷带、干粮与引火松明。压在篮底的粗麻纸条字迹仓促却克制：『先看檐下收的雨水，再看引溪水的木槽。别急着上教堂。』",
        "grants_item": "洁净绷带 ×1"
      },
      {
        "clue_id": "02A",
        "title": "檐下雨水桶",
        "site_id": "02",
        "locked": true,
        "scene_object": "03_Dioramas/POI_02/POI02_Eave_Rain_Barrel",
        "unity_mvp_text": "掬起一捧，水清见底，没有异味，也没有沉积。桶接的是屋檐雨水，并不通东溪。",
        "polished_text": "掬起一捧桶中水，冰凉清澈，桶壁只挂着寻常青苔，没有腥味，也没有半点紫黑沉积。这只橡木桶只接屋檐落下的秋雨，与村东山溪毫无瓜葛。",
        "deduction_tag": "rules_out_airborne_plague"
      },
      {
        "clue_id": "02B",
        "title": "紫壳引水木槽",
        "site_id": "02",
        "locked": true,
        "scene_object": "03_Dioramas/POI_02/POI02_Feed_Blighted_Trough",
        "unity_mvp_text": "入水木嘴下凝着紫黑色的硬壳，刮开表层仍有新迹。院里的两处水源，只有从东溪引来的这一处染了色。",
        "polished_text": "引水木嘴下方结着一圈厚实的紫黑色硬壳，像干涸的劣质松脂又泛着金属油光；用刀背刮去表层，底下仍是湿润的新迹。同一座院里的两处水源，唯有通向东溪的这一处被彻底染色。",
        "deduction_tag": "pinpoints_east_creek"
      },
      {
        "clue_id": "03",
        "title": "桦林牧门",
        "site_id": "03",
        "locked": true,
        "scene_object": "03_Dioramas/POI_03/POI03_Fork_Pasture_Gate",
        "unity_mvp_text": "门柱上刻着两个方向：低路贴溪，经过湿石缺口；高路攀上后坡，通往冬草棚。若要追查水色，应沿低路溯源。",
        "polished_text": "粗糙的桦木门柱上刻着牧人熟悉的双岔记号：低路沿东溪深入饮水滩与湿石缺口，能步步印证水色与兽迹；高路则折向西侧干驮道爬往冬草棚，避开滩边恶犬的同时可居高俯瞰整条溪沟。",
        "deduction_tag": "unlocks_route_strategy"
      },
      {
        "clue_id": "04_proposed",
        "title": "湿石缺口 · 卷边水草与伏流石壳",
        "site_id": "04",
        "locked": false,
        "status": "proposed_cr",
        "suggested_scene_object": "03_Dioramas/POI_04/POI04_Curled_Reeds_And_Crust",
        "text": "东溪在此潜入乱石成为伏流。缺口石根凝着与牲口院相同的紫黑硬壳，岸边水草的叶片边缘尽数向内焦卷；贴耳细听，乱石深处仍传来偏向东北折沟的潺潺水声。"
      },
      {
        "clue_id": "05",
        "title": "裂岩洼 · 魔力碎片",
        "site_id": "05",
        "locked": true,
        "scene_object": "03_Dioramas/POI_05/05 | Embedded shard 01",
        "unity_mvp_text": "上方泉眼仍清。溪水流过这枚嵌在石缝里的碎片才泛出暗紫：牲口院木槽里的沉积，就来自这里。",
        "polished_text": "上方岩壁渗出的泉眼清亮如镜；可山泉一旦跌落下方岩台、冲刷过这枚深嵌石缝的暗紫棱晶碎片，水色便瞬间浊化成浓稠李紫。牲口院木槽里的硬壳、试验田里发狂的农夫与污液秽物，全都顺着这一条裂纹流进村子。",
        "deduction_tag": "confirms_shard_origin"
      },
      {
        "clue_id": "R4",
        "title": "紫泥侧袋 · 污染样本",
        "site_id": "05",
        "locked": true
      },
      {
        "clue_id": "prop_church01_altar_covenant",
        "title": "祭坛暗格 · 三年前的封口免税契",
        "site_id": "06",
        "locked": false,
        "status": "proposed_cr",
        "inspect_text": "一张盖着残缺灰蜡印的羊皮契书，写明三年前雪冬领地教士将一枚『失封残片』托付桦坡村守堂人秘埋东北折沟，换取全村三年免冬税；契末附着一行颤抖的朱砂批注：『不可见水，不可见火，不可告知守门人。』"
      },
      {
        "clue_id": "06_proposed",
        "site_id": "06",
        "status": "proposed_cr",
        "suggested_scene_object": "03_Dioramas/POI_06/POI06_Graveyard_Vista_Overlook",
        "title": "教堂后坡 · 全村水线俯瞰点",
        "text": "站在墓园矮墙后向下望去，东北深林最深的紫斑像一道未结痂的伤口，沿着东溪一路褪淡着缠进牲口院；而西坡的农舍与麦田仍维持着初秋麦秆的暖黄。整座村庄的病灶与地势，此刻一目了然。"
      },
      {
        "site_id": "01",
        "clue_id": "prop_house01_purple_jar",
        "status": "proposed_cr",
        "title": "药架暗格里的封蜡陶罐",
        "inspect_text": "陶罐口封了两层蜂蜡，揭开后里面盛着半罐从牲口院木槽刮下的紫黑硬壳，罐身贴着玛尔塔的细字纸条：『初九取样，沸煮不化，遇炉火星即爆裂，切忌近火。』"
      },
      {
        "site_id": "01",
        "clue_id": "prop_house01_herbal_ledger",
        "status": "proposed_cr",
        "title": "草药师的越冬欠账簿",
        "inspect_text": "翻开的粗纸册子记着村里十二户人家赊欠的伤药与安神汤，末尾一行划掉了三次：『若报领地疫官，冬前封栅，全村无盐无粮。再撑五日，待我试出解方。』"
      },
      {
        "site_id": "06",
        "clue_id": "prop_church01_parish_roll",
        "status": "proposed_cr",
        "title": "桦坡村生卒与冬祭名录",
        "inspect_text": "名录停在十天前。东院佃农托尔芬一家的名字旁画着焦黑的炭圈，旁注：『执意抢收东溪三亩冬麦，劝阻无效，眼神发直。』"
      }
    ],
    "chain": [
      {
        "step": 1,
        "stage_id": "orient_and_hook",
        "site_id": "01",
        "clue_ids": [
          "R1"
        ],
        "question": "村庄到底出了什么乱子，为什么没人往教堂跑？",
        "evidence": "穿过窄巷抬头可见木教堂定方向，但喊声与牛铃全在东院；守门人补给篮底的纸条写明先比对雨水桶与引溪木槽。",
        "deduction": "危机焦点在村东牲口院的水源，必须实地查验两处容器。"
      },
      {
        "step": 2,
        "stage_id": "clean_vs_blighted_water",
        "site_id": "02",
        "clue_ids": [
          "02A",
          "02B"
        ],
        "question": "牲口发狂是天降瘟疫，还是水源受污？",
        "evidence": "同一视野内，檐下雨水桶（02A）清亮无异味；引东溪水的木槽（02B）在入水木嘴下凝出紫黑硬壳，刮开仍有新迹。",
        "deduction": "排除天瘟与全村空气疫病，污染完全沿东溪水线自上游流下；抬头顺木嘴正对桦林牧门。"
      },
      {
        "step": 3,
        "stage_id": "fork_choice_and_subsurface",
        "site_id": "03",
        "secondary_site_id": "04",
        "clue_ids": [
          "03",
          "04_proposed"
        ],
        "question": "如何在牧门岔路取舍，并在伏流处不丢水线？",
        "evidence": "03 牧门外低路贴溪留有牛蹄印与倒伏水草（途经 M1/M2），高路经冬草棚可俯瞰溪沟并避开脱群牧犬；04 湿石缺口处水钻入碎石，但卷边草叶、石根紫壳与缺口后重响的水声指向同一上游。",
        "deduction": "即便不依赖色彩，地貌、植被畸变与声音也已把源头锁死在东北深林折沟；而下游东溪试验田已被失心农夫与秽物占据。"
      },
      {
        "step": 4,
        "stage_id": "creek_clash_and_source",
        "site_id": "05",
        "encounter_id": "encounter.harvest_creek",
        "clue_ids": [
          "05",
          "R4"
        ],
        "question": "暗紫污液究竟从何而来？",
        "evidence": "压制东溪试验田的失心农夫与污液喷吐者后溯流至 05 裂岩洼：上方岩壁泉眼依然清澈，溪水只有在冲刷过下方岩台缝隙里的魔力碎片后才泛出深紫。",
        "deduction": "源头并非地脉自然恶化，而是人为遗留或埋藏的异质魔力碎片被水流冲蚀所致。"
      },
      {
        "step": 5,
        "stage_id": "second_sight_and_reckoning",
        "site_id": "06",
        "interior_id": "church_01",
        "clue_ids": [
          "06_proposed",
          "prop_church01_altar_covenant"
        ],
        "question": "是谁把这枚碎片留在了桦坡村的水源上头？",
        "evidence": "从 06 教堂后坡回望，东北深林紫斑、渐淡的东溪、牲口院与西坡金黄农院第一次落在同一幅视野里；步入 church_01 木教堂，在老守堂人的旧账与祭坛暗格中拼出三年前封雪夜的真相。",
        "deduction": "做出第一章终局抉择（破缄清源 / 以身承印 / 暂封缓图），并锁定指向北境旧教会与主封印失窃案的后续航向。"
      }
    ],
    "interiors": [
      {
        "id": "house_01",
        "name": "村口农舍 · 草药师烘干间",
        "role": "村口农舍（可进入室内）",
        "blender_xy": [
          155.0,
          49.0
        ],
        "resident_npc": "npc.herbalist",
        "atmosphere": "屋梁下悬满倒挂的止血草、干艾与风干松菌，炉灶余温混着苦涩草药味。靠窗的长木桌上摆着研钵与麻布包，但最里侧药架底层的木门却被人用一根铁钉别住，门缝里透出一丝与东院木槽相同的腥甜铁锈味。",
        "proposed_interactables": [
          {
            "clue_id": "prop_house01_purple_jar",
            "status": "proposed_cr",
            "title": "药架暗格里的封蜡陶罐",
            "inspect_text": "陶罐口封了两层蜂蜡，揭开后里面盛着半罐从牲口院木槽刮下的紫黑硬壳，罐身贴着玛尔塔的细字纸条：『初九取样，沸煮不化，遇炉火星即爆裂，切忌近火。』"
          },
          {
            "clue_id": "prop_house01_herbal_ledger",
            "status": "proposed_cr",
            "title": "草药师的越冬欠账簿",
            "inspect_text": "翻开的粗纸册子记着村里十二户人家赊欠的伤药与安神汤，末尾一行划掉了三次：『若报领地疫官，冬前封栅，全村无盐无粮。再撑五日，待我试出解方。』"
          }
        ]
      },
      {
        "id": "church_01",
        "name": "陡顶木教堂 · 礼拜堂与祭坛",
        "role": "陡顶木教堂（可进入室内）",
        "blender_xy": [
          118.0,
          139.5
        ],
        "resident_npc": "npc.chapel_keeper",
        "atmosphere": "参考挪威 Urnes 木构形制的陡顶堂身在傍晚格外阴冷，高窗透进几缕斜斜的残光，照亮长椅上积了薄灰的松木纹。神龛前的油灯只点着半盏，空荡荡的礼拜堂听不见祷告，只有祭坛后方木板踩上去时发出轻微的空响。",
        "proposed_interactables": [
          {
            "clue_id": "prop_church01_altar_covenant",
            "status": "proposed_cr",
            "title": "祭坛暗格 · 三年前的封口免税契",
            "inspect_text": "一张盖着残缺灰蜡印的羊皮契书，写明三年前雪冬领地教士将一枚『失封残片』托付桦坡村守堂人秘埋东北折沟，换取全村三年免冬税；契末附着一行颤抖的朱砂批注：『不可见水，不可见火，不可告知守门人。』"
          },
          {
            "clue_id": "prop_church01_parish_roll",
            "status": "proposed_cr",
            "title": "桦坡村生卒与冬祭名录",
            "inspect_text": "名录停在十天前。东院佃农托尔芬一家的名字旁画着焦黑的炭圈，旁注：『执意抢收东溪三亩冬麦，劝阻无效，眼神发直。』"
          }
        ]
      }
    ],
    "encounters": [
      {
        "encounter_id": "encounter.harvest_creek",
        "contract_alias": "chapter1_harvest_creek",
        "name": "东溪 · 收割后的试验田",
        "location_context": "位于村东牲口院北侧与东溪浅湾交界处，割去半茬的秋麦田与三段东溪浅滩交错分布。",
        "units": [
          {
            "slot": "protagonist",
            "unit_id": "hero.protagonist",
            "role": "守门人（玩家操控）"
          },
          {
            "slot": "warden",
            "unit_id": "ally.spirit_warden",
            "role": "守誓之灵（玩家操控）"
          },
          {
            "slot": "farmer_a",
            "unit_id": "enemy.crazed_farmer",
            "role": "失心农夫 · 托尔芬（Reaper 线索，先攻极高，带借机挥砍）"
          },
          {
            "slot": "farmer_b",
            "unit_id": "enemy.crazed_farmer",
            "role": "失心帮工（从东南麦田包抄）"
          },
          {
            "slot": "spitter",
            "unit_id": "enemy.ooze_spitter",
            "role": "污液喷吐者（盘踞北侧溪湾，远程抛投紫液并暗紫抽击）"
          }
        ],
        "tactical_surfaces": [
          {
            "id": "creek.shallows",
            "kind": "Water",
            "lore_note": "东溪浅滩，可用连锁闪电导电成感电水泊。"
          },
          {
            "id": "creek.bend",
            "kind": "Water",
            "lore_note": "溪弯积水处，可借水龙扩大水域或冲淡暗紫污液。"
          },
          {
            "id": "creek.ford",
            "kind": "Water",
            "lore_note": "北侧涉水浅口，紧邻污液喷吐者站位。"
          },
          {
            "id": "wheat.edge",
            "kind": "DryWheat",
            "lore_note": "田埂干枯麦茬，遇火球瞬燃封锁失心农夫走位。"
          },
          {
            "id": "wheat.row",
            "kind": "DryWheat",
            "lore_note": "连片收割麦行，与暗紫污液交界时可触发暗紫爆燃。"
          }
        ],
        "narrative_hook": "并非冷血屠村——托尔芬等人是饮下东溪紫水后被“抢收交冬税”的执念逼疯的乡邻；玩家在战前对峙可尝试唤回他半秒清明以获取战术破绽，但唯有先压制失心者并清除污液喷吐者，才能打通溯源与救援的通路。"
      }
    ],
    "monster_zones": [
      {
        "zone_id": "M1",
        "name": "饮水滩 · 脱群牧犬",
        "enemy_archetype": "fauna.blighted_hound",
        "count": 1,
        "spawn_points_xy": [
          [
            327.5,
            131.02
          ]
        ],
        "respawn_rule": "一次遭遇；清除后本章不补。",
        "bypass_hint": "靠近饮水滩才会惊动；走冬草棚高路可完全避开。",
        "xy": [
          327.5,
          131.016667
        ],
        "polygon": [
          [
            312.5,
            137.0
          ],
          [
            320.0,
            143.5
          ],
          [
            333.0,
            144.0
          ],
          [
            343.5,
            139.0
          ],
          [
            344.0,
            130.5
          ],
          [
            338.0,
            119.5
          ],
          [
            326.0,
            115.5
          ],
          [
            316.0,
            122.5
          ]
        ]
      },
      {
        "zone_id": "M2",
        "name": "石沟泥窝 · 拱泥野猪",
        "enemy_archetype": "fauna.blighted_boar",
        "count": 1,
        "spawn_points_xy": [
          [
            367.5,
            163.52
          ]
        ],
        "respawn_rule": "可补；农院休整后，下次进林最多恢复到 1 只。",
        "bypass_hint": "盘踞溪西泥窝；仅强抢低路近道时接敌，走草棚支路至湿石缺口会合可避开。",
        "xy": [
          367.5,
          163.516667
        ],
        "polygon": [
          [
            350.0,
            168.5
          ],
          [
            357.0,
            174.0
          ],
          [
            371.5,
            172.5
          ],
          [
            379.0,
            169.5
          ],
          [
            382.0,
            162.5
          ],
          [
            375.0,
            155.0
          ],
          [
            362.5,
            151.5
          ],
          [
            354.0,
            156.0
          ]
        ]
      },
      {
        "zone_id": "M3",
        "name": "杉根背坡 · 灰狼窝",
        "enemy_archetype": "fauna.blighted_wolf",
        "count": 2,
        "spawn_points_xy": [
          [
            362.5,
            243.52
          ],
          [
            373.5,
            235.52
          ]
        ],
        "respawn_rule": "一次遭遇；按个体记录，击退一只不会补成两只。",
        "bypass_hint": "两只灰狼不守碎片；沿低路东缘可从巢外通过，从西侧切入巢心才同时接敌。",
        "xy": [
          362.5,
          243.516667
        ],
        "polygon": [
          [
            352.5,
            243.0
          ],
          [
            357.0,
            250.5
          ],
          [
            366.5,
            254.5
          ],
          [
            376.5,
            251.0
          ],
          [
            383.0,
            245.0
          ],
          [
            384.5,
            236.0
          ],
          [
            375.0,
            228.0
          ],
          [
            361.5,
            227.5
          ],
          [
            354.0,
            233.5
          ]
        ]
      }
    ],
    "resource_zones": [
      {
        "zone_id": "R1",
        "name": "共用农院 · 守门人补给",
        "item": "洁净绷带 ×1",
        "points_xy": [
          [
            161.5,
            48.0
          ]
        ],
        "respawn_rule": "一次领取。",
        "narrative_note": "村民默许取用的保底补给篮，不必撬民宅或先开战即可拿到第一次进林的急救物资。",
        "xy": [
          161.5,
          48.0
        ],
        "polygon": [
          [
            150.5,
            50.0
          ],
          [
            157.0,
            55.5
          ],
          [
            166.5,
            54.0
          ],
          [
            171.0,
            49.0
          ],
          [
            167.0,
            40.5
          ],
          [
            157.5,
            38.5
          ],
          [
            150.5,
            44.0
          ]
        ]
      },
      {
        "zone_id": "R2",
        "name": "桦林向阳坡 · 药草带",
        "item": "止血草：2 丛，各 1 份",
        "points_xy": [
          [
            221.0,
            144.0
          ],
          [
            232.0,
            138.0
          ]
        ],
        "respawn_rule": "可补；农院休整后只补已采的丛，总数不超过 2。",
        "narrative_note": "牧门西侧干燥向阳坡的洁净草药，不沾东溪紫泥；草药师玛尔塔平日也常来此采药。",
        "xy": [
          221.0,
          144.0
        ],
        "polygon": [
          [
            210.5,
            142.0
          ],
          [
            217.0,
            151.0
          ],
          [
            227.5,
            153.0
          ],
          [
            239.0,
            148.0
          ],
          [
            240.0,
            136.5
          ],
          [
            231.5,
            132.0
          ],
          [
            219.0,
            133.5
          ]
        ]
      },
      {
        "zone_id": "R3",
        "name": "冬草棚 · 牧人留粮",
        "item": "旅行口粮 ×1",
        "points_xy": [
          [
            261.0,
            188.5
          ]
        ],
        "respawn_rule": "一次领取。",
        "narrative_note": "绕行高路的实在回报：棚内木梁悬着防水油布裹好的口粮袋，棚后高台可俯瞰整条溪沟。",
        "xy": [
          261.0,
          188.5
        ],
        "polygon": [
          [
            246.5,
            196.5
          ],
          [
            257.0,
            198.5
          ],
          [
            268.0,
            194.5
          ],
          [
            270.0,
            184.5
          ],
          [
            260.5,
            180.5
          ],
          [
            249.0,
            185.0
          ]
        ]
      },
      {
        "zone_id": "R4",
        "name": "紫泥侧袋 · 沉积样本",
        "item": "污染样本 ×1",
        "points_xy": [
          [
            386.5,
            241.0
          ]
        ],
        "respawn_rule": "一次采样；不是碎片本体。",
        "narrative_note": "狼窝东缘湿岩处可刮取的一份高浓紫黑沉积物，不可食用、不可交易，专用于补充调查手记并在教堂对质中作为铁证（贴溪西岸靠近可避开狼巢核心）。",
        "xy": [
          386.5,
          241.0
        ],
        "polygon": [
          [
            375.0,
            244.5
          ],
          [
            379.5,
            248.5
          ],
          [
            390.0,
            247.5
          ],
          [
            391.5,
            240.0
          ],
          [
            388.5,
            233.5
          ],
          [
            381.0,
            232.0
          ],
          [
            376.0,
            235.5
          ]
        ]
      }
    ],
    "water": [
      [
        [
          407.5,
          262.5
        ],
        [
          405.772656,
          261.332667
        ],
        [
          404.517624,
          260.201069
        ],
        [
          403.691334,
          259.100363
        ],
        [
          403.250219,
          258.025709
        ],
        [
          403.150708,
          256.972266
        ],
        [
          403.349235,
          255.935193
        ],
        [
          403.80223,
          254.90965
        ],
        [
          404.466125,
          253.890794
        ],
        [
          405.297352,
          252.873786
        ],
        [
          406.252341,
          251.853784
        ],
        [
          407.287524,
          250.825947
        ],
        [
          408.359332,
          249.785434
        ],
        [
          409.424198,
          248.727405
        ],
        [
          410.438553,
          247.647019
        ],
        [
          411.358827,
          246.539434
        ],
        [
          412.141452,
          245.399809
        ],
        [
          412.742861,
          244.223304
        ],
        [
          413.119484,
          243.005078
        ],
        [
          413.227752,
          241.740289
        ],
        [
          413.024098,
          240.424097
        ],
        [
          412.464952,
          239.051661
        ],
        [
          411.506747,
          237.61814
        ],
        [
          409.804224,
          235.8248
        ],
        [
          406.928,
          233.4
        ],
        [
          403.967296,
          231.3592
        ],
        [
          401.008128,
          229.6256
        ],
        [
          398.136512,
          228.1224
        ],
        [
          395.438464,
          226.7728
        ],
        [
          393.0,
          225.5
        ],
        [
          390.907136,
          224.2272
        ],
        [
          389.245888,
          222.8776
        ],
        [
          388.102272,
          221.3744
        ],
        [
          387.562304,
          219.6408
        ],
        [
          387.712,
          217.6
        ],
        [
          388.637376,
          215.1752
        ],
        [
          390.116551,
          212.59593
        ],
        [
          391.553909,
          210.299915
        ],
        [
          392.887489,
          208.235012
        ],
        [
          394.068133,
          206.350695
        ],
        [
          395.046683,
          204.596442
        ],
        [
          395.773982,
          202.921729
        ],
        [
          396.200871,
          201.276033
        ],
        [
          396.278192,
          199.608831
        ],
        [
          395.956788,
          197.869598
        ],
        [
          395.1875,
          196.007812
        ],
        [
          393.921171,
          193.97295
        ],
        [
          392.108642,
          191.714486
        ],
        [
          389.700757,
          189.181899
        ],
        [
          388.070312,
          186.375
        ],
        [
          387.438368,
          183.541667
        ],
        [
          387.500868,
          180.708333
        ],
        [
          388.257812,
          177.875
        ],
        [
          389.709201,
          175.041667
        ],
        [
          391.855035,
          172.208333
        ],
        [
          393.536883,
          170.242713
        ],
        [
          394.502974,
          168.524688
        ],
        [
          394.993159,
          166.759072
        ],
        [
          395.007436,
          164.945866
        ],
        [
          394.545806,
          163.085068
        ],
        [
          393.608269,
          161.176681
        ],
        [
          392.194825,
          159.220702
        ],
        [
          390.305473,
          157.217133
        ],
        [
          387.940214,
          155.165973
        ],
        [
          385.099048,
          153.067222
        ],
        [
          381.933312,
          150.87216
        ],
        [
          378.769024,
          149.00912
        ],
        [
          375.584,
          147.58
        ],
        [
          372.402816,
          146.47728
        ],
        [
          369.250048,
          145.59344
        ],
        [
          366.150272,
          144.82096
        ],
        [
          363.128064,
          144.05232
        ],
        [
          360.208,
          143.18
        ],
        [
          357.414656,
          142.09648
        ],
        [
          354.772608,
          140.69424
        ],
        [
          352.306432,
          138.86576
        ],
        [
          350.040704,
          136.50352
        ],
        [
          348.0,
          133.5
        ],
        [
          346.546465,
          130.638666
        ],
        [
          345.555394,
          128.027697
        ],
        [
          344.938229,
          125.62664
        ],
        [
          344.606414,
          123.395044
        ],
        [
          344.471392,
          121.292456
        ],
        [
          344.444606,
          119.278426
        ],
        [
          344.4375,
          117.3125
        ],
        [
          344.361516,
          115.354227
        ],
        [
          344.128098,
          113.363156
        ],
        [
          343.648688,
          111.298834
        ],
        [
          342.83473,
          109.120809
        ],
        [
          341.597668,
          106.78863
        ],
        [
          339.848943,
          104.261844
        ],
        [
          337.5,
          101.5
        ],
        [
          336.026477,
          99.713512
        ],
        [
          335.166087,
          97.968488
        ],
        [
          334.830526,
          96.258017
        ],
        [
          334.931491,
          94.57519
        ],
        [
          335.380678,
          92.913094
        ],
        [
          336.089785,
          91.26482
        ],
        [
          336.970508,
          89.623457
        ],
        [
          337.934542,
          87.982093
        ],
        [
          338.893586,
          86.333819
        ],
        [
          339.759335,
          84.671724
        ],
        [
          340.443487,
          82.988896
        ],
        [
          340.857737,
          81.278426
        ],
        [
          340.913782,
          79.533402
        ],
        [
          340.52332,
          77.746914
        ],
        [
          339.598046,
          75.912051
        ],
        [
          337.905333,
          73.834069
        ],
        [
          335.648148,
          71.184499
        ],
        [
          333.628,
          68.556
        ],
        [
          331.901778,
          65.946464
        ],
        [
          330.52637,
          63.353783
        ],
        [
          329.558667,
          60.775852
        ],
        [
          329.055556,
          58.210562
        ],
        [
          329.073926,
          55.655808
        ],
        [
          329.670667,
          53.109481
        ],
        [
          330.902667,
          50.569476
        ],
        [
          332.826815,
          48.033684
        ],
        [
          335.5,
          45.5
        ],
        [
          337.287539,
          44.201716
        ],
        [
          339.26016,
          43.06971
        ],
        [
          341.381647,
          42.077516
        ],
        [
          343.615785,
          41.198669
        ],
        [
          345.926358,
          40.406705
        ],
        [
          348.277151,
          39.675157
        ],
        [
          350.631948,
          38.977561
        ],
        [
          352.954535,
          38.287452
        ],
        [
          355.208695,
          37.578365
        ],
        [
          357.358214,
          36.823835
        ],
        [
          359.366877,
          35.997396
        ],
        [
          361.198466,
          35.072583
        ],
        [
          362.816768,
          34.022932
        ],
        [
          364.185568,
          32.821977
        ],
        [
          365.268648,
          31.443254
        ],
        [
          366.029795,
          29.860297
        ],
        [
          366.432793,
          28.04664
        ],
        [
          366.441426,
          25.97582
        ],
        [
          366.019479,
          23.621371
        ],
        [
          365.130737,
          20.956827
        ],
        [
          363.679931,
          17.759999
        ],
        [
          362.148789,
          14.670492
        ],
        [
          360.762976,
          12.051776
        ],
        [
          359.522491,
          9.844011
        ],
        [
          358.427336,
          7.987355
        ],
        [
          357.477509,
          6.421967
        ],
        [
          356.67301,
          5.088006
        ],
        [
          356.013841,
          3.925631
        ],
        [
          355.5,
          2.875
        ],
        [
          355.131488,
          1.876272
        ],
        [
          354.908304,
          0.869606
        ],
        [
          354.83045,
          -0.204839
        ],
        [
          354.897924,
          -1.406905
        ],
        [
          355.110727,
          -2.796433
        ],
        [
          355.468858,
          -4.433264
        ],
        [
          355.972318,
          -6.377239
        ],
        [
          356.621107,
          -8.6882
        ],
        [
          357.0,
          -10.0
        ]
      ]
    ],
    "dialogue": {
      "schema_version": "1.0",
      "chapter_id": "chapter1_birchfold",
      "chapter_title": "第一章 · 被污染的村庄（桦坡村与冬牧林）",
      "region_id": "birchfold",
      "speakers": {
        "hero.protagonist": {
          "name": "守门人",
          "english_name": "Gatekeeper",
          "portrait_key": "Gatekeeper",
          "accent_color": "#d6ae60"
        },
        "ally.spirit_warden": {
          "name": "守誓之灵",
          "english_name": "OathSpirit",
          "portrait_key": "OathSpirit",
          "accent_color": "#6fb3a6"
        },
        "npc.herbalist": {
          "name": "草药师 · 玛尔塔",
          "english_name": "Herbalist",
          "portrait_key": "Herbalist",
          "accent_color": "#9ab368"
        },
        "npc.chapel_keeper": {
          "name": "老守堂人 · 奥尔德里克",
          "english_name": "ChapelKeeper",
          "portrait_key": "ChapelKeeper",
          "accent_color": "#b8956a"
        },
        "enemy.crazed_farmer": {
          "name": "失心农夫 · 托尔芬",
          "english_name": "Reaper",
          "portrait_key": "Reaper",
          "accent_color": "#c95f44"
        },
        "enemy.ooze_spitter": {
          "name": "污液喷吐者",
          "english_name": "OozeSpitter",
          "portrait_key": "OozeSpitter",
          "accent_color": "#9b649c"
        },
        "env.narrator": {
          "name": "环境叙事",
          "english_name": "Narrator",
          "portrait_key": "None",
          "accent_color": "#9a9580"
        }
      },
      "clue_catalog": {
        "R1": {
          "title": "守门人补给篮",
          "site_id": "01",
          "locked": true
        },
        "02A": {
          "title": "檐下雨水桶",
          "site_id": "02",
          "locked": true
        },
        "02B": {
          "title": "紫壳引水木槽",
          "site_id": "02",
          "locked": true
        },
        "03": {
          "title": "桦林牧门",
          "site_id": "03",
          "locked": true
        },
        "04_proposed": {
          "title": "湿石缺口 · 卷边水草",
          "site_id": "04",
          "locked": false
        },
        "05": {
          "title": "裂岩洼 · 魔力碎片",
          "site_id": "05",
          "locked": true
        },
        "R4": {
          "title": "紫泥侧袋 · 污染样本",
          "site_id": "05",
          "locked": true
        },
        "prop_church01_altar_covenant": {
          "title": "祭坛暗格 · 封口免税契",
          "site_id": "06",
          "locked": false
        }
      },
      "stats_schema": {
        "observation": {
          "label": "观察",
          "base_bonus": 3
        },
        "persuasion": {
          "label": "说服",
          "base_bonus": 2
        },
        "oath_sense": {
          "label": "誓约感应",
          "base_bonus": 3
        }
      },
      "scenes": [
        {
          "scene_id": "dlg_01_intro_courtyard",
          "title": "01 · 共用农院开场（清浊双水悬念）",
          "location_id": "01",
          "location_name": "01 / 06 · 西南暖坡 · 共用农院",
          "recommended_clues": [],
          "start_node": "intro_01",
          "nodes": {
            "intro_01": {
              "speaker": "env.narrator",
              "mood": "atmospheric",
              "text": "初秋傍晚的斜阳压在西南坡田上。穿过只容一头牛通行的窄巷，西侧山肩那座陡顶木教堂的尖顶正露在灰屋脊上。可共用农院里没人往教堂跑——急促的牛铃与人的怒喊，全都从村东低地传来。",
              "choices": [
                {
                  "choice_id": "c_intro_continue",
                  "label": "提稳风灯，听守誓之灵的感应",
                  "next_node": "intro_02"
                }
              ]
            },
            "intro_02": {
              "speaker": "ally.spirit_warden",
              "mood": "cold",
              "text": "（灯晕边缘浮出一道淡青微光）钟楼是哑的，旧誓的灰铜铃却响过了。风从东面吹过来，带着湿泥、腥油，还有一丝……旧封撕裂后的铁锈味。",
              "choices": [
                {
                  "choice_id": "c_intro_inspect_r1",
                  "label": "检查廊下留给守门人的补给篮（获取线索 R1）",
                  "next_node": "intro_03_basket"
                },
                {
                  "choice_id": "c_intro_look_church",
                  "label": "【观察 DC 11】先抬头打量西坡木教堂与院中泥印",
                  "check": {
                    "stat": "observation",
                    "dc": 11,
                    "success_node": "intro_03_church_success",
                    "fail_node": "intro_03_church_fail"
                  }
                },
                {
                  "choice_id": "c_intro_sense_oath",
                  "label": "【誓约感应 DC 12】追问守誓之灵：那股铁锈味是什么来头？",
                  "check": {
                    "stat": "oath_sense",
                    "dc": 12,
                    "success_node": "intro_03_oath_success",
                    "fail_node": "intro_03_oath_fail"
                  }
                }
              ]
            },
            "intro_03_church_success": {
              "speaker": "hero.protagonist",
              "mood": "analytical",
              "set_flags": [
                "flag_noticed_empty_church"
              ],
              "text": "教堂的木门从里面拴着，石阶上落了一层干桦叶，少说三天没人上去了。院里的新鞋印全朝东院跑——村民自己都不信祷告能治东边的病。",
              "choices": [
                {
                  "choice_id": "c_intro_after_church_s",
                  "label": "俯身查看廊下的守门人补给篮（获取线索 R1）",
                  "next_node": "intro_03_basket"
                }
              ]
            },
            "intro_03_church_fail": {
              "speaker": "env.narrator",
              "mood": "neutral",
              "text": "夕阳从木教堂陡顶后斜刺过来，晃得屋脊一片发白。你只看清院门外泥地被踏得很乱，暂时摸不清教堂里是否有人。",
              "choices": [
                {
                  "choice_id": "c_intro_after_church_f",
                  "label": "先检查廊下的守门人补给篮（获取线索 R1）",
                  "next_node": "intro_03_basket"
                }
              ]
            },
            "intro_03_oath_success": {
              "speaker": "ally.spirit_warden",
              "mood": "grim",
              "set_flags": [
                "flag_sensed_seal_tang"
              ],
              "text": "不是寻常瘴气，也不是牲口瘟病。那种气息像从潮湿的铅封匣子里渗出来的——有人把不该见水的东西，留在了这片山谷的高处。",
              "choices": [
                {
                  "choice_id": "c_intro_after_oath_s",
                  "label": "检查廊下的守门人补给篮（获取线索 R1）",
                  "next_node": "intro_03_basket"
                }
              ]
            },
            "intro_03_oath_fail": {
              "speaker": "ally.spirit_warden",
              "mood": "cold",
              "text": "距离太远，村烟与牛粪味搅乱了水气。与其在这里猜，不如去看看是什么让东院的牲口发了疯。",
              "choices": [
                {
                  "choice_id": "c_intro_after_oath_f",
                  "label": "检查廊下的守门人补给篮（获取线索 R1）",
                  "next_node": "intro_03_basket"
                }
              ]
            },
            "intro_03_basket": {
              "speaker": "env.narrator",
              "mood": "clue",
              "grant_clues": [
                "R1"
              ],
              "set_flags": [
                "flag_read_r1_note"
              ],
              "text": "柳条篮里分装了洁净绷带、干粮与引火松明。压在篮底的粗麻纸条字迹仓促：『先看檐下收的雨水，再看引溪水的木槽。别急着上教堂。』",
              "choices": [
                {
                  "choice_id": "c_intro_reply_pragmatic",
                  "label": "「写纸条的人脑子还清醒。去东院看看那两处水。」",
                  "next_node": "intro_end"
                },
                {
                  "choice_id": "c_intro_reply_wary",
                  "label": "「不让上教堂，偏偏挂了守门人的铃。这村子里藏着两本账。」",
                  "set_flags": [
                    "flag_suspected_two_ledgers"
                  ],
                  "next_node": "intro_end"
                }
              ]
            },
            "intro_end": {
              "speaker": "ally.spirit_warden",
              "mood": "cold",
              "text": "檐水清，溪水浊——纸条已经把破题的法子递到你手里。顺路先过村口农舍，草药师玛尔塔正在门廊外盯着我们；或者直接去村东牲口院查验双水。",
              "scene_end": {
                "summary": "开场定调完成：已获得守门人补给（洁净绷带 ×1）与核心线索 R1，明确『清浊双水对比』的调查方向。",
                "next_scene": "dlg_02_herbalist_clue"
              }
            }
          }
        },
        {
          "scene_id": "dlg_02_herbalist_clue",
          "title": "02 · 与草药师玛尔塔交涉（双水对质与私心）",
          "location_id": "house_01",
          "location_name": "村口农舍（house_01）/ 牲口院（02）旁",
          "recommended_clues": [
            "R1",
            "02A",
            "02B"
          ],
          "start_node": "herb_01",
          "nodes": {
            "herb_01": {
              "speaker": "npc.herbalist",
              "mood": "guarded",
              "text": "（在围裙上擦掉指尖的草汁，抬眼扫过你手里的暖油灯）真把守门人叫来了？行吧，东院那头小母牛顶翻了空槽，拉门的小伙子胳膊拉了个口子，我已经给他敷了止血草。秋燥加饲料受潮，牲口闹脾气罢了——你若是来查疫病封村的，趁天黑前原路回去最好。",
              "choices": [
                {
                  "choice_id": "c_herb_both_water",
                  "label": "【需线索 02A + 02B】亮出双水铁证：「檐下雨水桶清得见底，只有引东溪水的木槽结了紫黑硬壳。别拿饲料受潮糊弄我。」",
                  "requires_clues": [
                    "02A",
                    "02B"
                  ],
                  "next_node": "herb_02_both_water"
                },
                {
                  "choice_id": "c_herb_only_trough",
                  "label": "【需线索 02B】「牲口院木槽底那圈紫黑硬壳刮开还有新迹。你每天在村里采药，不可能没见过。」",
                  "requires_clues": [
                    "02B"
                  ],
                  "next_node": "herb_02_partial_crust"
                },
                {
                  "choice_id": "c_herb_observe_hands",
                  "label": "【观察 DC 12】盯着她袖口与农舍门缝，确认她藏着什么",
                  "check": {
                    "stat": "observation",
                    "dc": 12,
                    "success_node": "herb_02_observe_success",
                    "fail_node": "herb_02_observe_fail"
                  }
                },
                {
                  "choice_id": "c_herb_ask_r1",
                  "label": "【需线索 R1】「补给篮底的纸条是你写的？谁叫你别让我先上教堂？」",
                  "requires_clues": [
                    "R1"
                  ],
                  "next_node": "herb_02_r1_probe"
                }
              ]
            },
            "herb_02_both_water": {
              "speaker": "npc.herbalist",
              "mood": "shaken",
              "set_flags": [
                "flag_marta_cornered"
              ],
              "text": "（玛尔塔擦手的动作骤然停住，低声骂了一句）……好眼力。行，我不跟你装糊涂。那确实不是天降瘟病，是东溪水坏了。两周前我就从引水木嘴下刮了一罐紫壳回来煎煮——水煮沸了它都不化，反倒溅到灶膛火星上『砰』地炸出一团紫火，差点烧了我半架干草。",
              "choices": [
                {
                  "choice_id": "c_herb_promise_no_quarantine",
                  "label": "「我只查水源，不替领主钉封村栅。把你知道的林路和旧事全说出来。」",
                  "set_flags": [
                    "flag_promised_marta_discretion"
                  ],
                  "next_node": "herb_03_trust_confession"
                },
                {
                  "choice_id": "c_herb_press_oath",
                  "label": "「你明知水有毒还压着两周，东溪那边的农夫已经喝疯了。旧誓可不管你怕不怕封村。」",
                  "set_flags": [
                    "flag_pressured_marta"
                  ],
                  "next_node": "herb_03_pressured_response"
                }
              ]
            },
            "herb_02_partial_crust": {
              "speaker": "npc.herbalist",
              "mood": "defensive",
              "text": "山里下过秋雨，泥碱顺水冲下来结壳也不稀奇。你连屋檐雨水有没有变浑都没比对过，凭什么咬定是东溪出了事？",
              "choices": [
                {
                  "choice_id": "c_herb_partial_persuade",
                  "label": "【说服 DC 12】「若真是山泥碱，你不会把农舍里间门钉得那么死。拖到头霜，全村牲口死光更活不成。」",
                  "check": {
                    "stat": "persuasion",
                    "dc": 12,
                    "success_node": "herb_02_both_water",
                    "fail_node": "herb_03_guarded_end"
                  }
                },
                {
                  "choice_id": "c_herb_partial_leave",
                  "label": "「行，我再去把雨水桶与木槽一并查清。」",
                  "next_node": "herb_03_guarded_end"
                }
              ]
            },
            "herb_02_observe_success": {
              "speaker": "hero.protagonist",
              "mood": "sharp",
              "set_flags": [
                "flag_spotted_marta_jar"
              ],
              "text": "你右手食指关节沾着洗不净的暗紫油渍，跟你农舍里间飘出来的腥甜铁锈味一模一样。你已经偷偷刮了木槽里的东西回来试药，对吧？",
              "choices": [
                {
                  "choice_id": "c_herb_obs_follow",
                  "label": "逼她正面回答",
                  "next_node": "herb_02_both_water"
                }
              ]
            },
            "herb_02_observe_fail": {
              "speaker": "npc.herbalist",
              "mood": "cold",
              "text": "别拿看贼的眼神盯着我的药架。屋里全是刚晒好的止血草和干艾，沾了夜露要发霉的。你要真想替村里办事，先去东边牲口院把两处水看明白再回来跟我说话。",
              "choices": [
                {
                  "choice_id": "c_herb_fail_persuade",
                  "label": "【说服 DC 13】「我不是领地疫官。你若隐瞒，今晚东溪试验田就会出人命。」",
                  "check": {
                    "stat": "persuasion",
                    "dc": 13,
                    "success_node": "herb_02_both_water",
                    "fail_node": "herb_03_guarded_end"
                  }
                },
                {
                  "choice_id": "c_herb_fail_withdraw",
                  "label": "「好，我去东院和溪边自己看。」",
                  "next_node": "herb_03_guarded_end"
                }
              ]
            },
            "herb_02_r1_probe": {
              "speaker": "npc.herbalist",
              "mood": "wary",
              "text": "纸条不是我写的，八成是东院那个被牛顶伤的老牧人托孩子塞进去的——他跟我一样，不想领主的铁骑把桦坡村当瘟村封了。至于为什么别先上教堂？呵呵，你去问问奥尔德里克老爹，这三年他为什么死活不许牧人进东北深林。",
              "choices": [
                {
                  "choice_id": "c_herb_r1_press",
                  "label": "「你刚才话里藏了半截——东溪水到底出了什么事？」",
                  "next_node": "herb_02_both_water"
                }
              ]
            },
            "herb_03_trust_confession": {
              "speaker": "npc.herbalist",
              "mood": "relieved",
              "set_flags": [
                "flag_marta_highroad_tip",
                "flag_know_aldric_spade",
                "flag_know_ooze_flammable"
              ],
              "text": "（她长吐一口气，往木教堂方向压低声音）记住三件事：第一，出了桦林牧门别硬闯饮水滩，那条喝脏水挣断绳的牧犬见人就咬，走西侧干驮道上**冬草棚高路**能避开它，棚梁上还挂着牧人留粮；第二，那紫泥**见明火就爆**，用活水倒能冲淡；第三，三年前大雪夜，我亲眼见老守堂人奥尔德里克提着铁锹往东北折沟里走，回来后就立了封山规矩。源头八成在那儿。",
              "choices": [
                {
                  "choice_id": "c_herb_trust_finish",
                  "label": "「够了。我去东溪试验田稳住托尔芬，再顺水上山。」",
                  "next_node": "herb_end"
                }
              ]
            },
            "herb_03_pressured_response": {
              "speaker": "npc.herbalist",
              "mood": "bitter",
              "set_flags": [
                "flag_marta_highroad_tip",
                "flag_know_ooze_flammable"
              ],
              "text": "（她冷笑一声，抓起一把止血草塞进木筐）站在干地上讲规矩当然轻松。要走就走吧——顺带提醒你一句，牧门外的饮水滩蹲着条发疯的断绳牧犬，怕挨咬就绕冬草棚高路；东溪紫泥碰火星会爆。至于东溪麦田里挥镰刀的托尔芬，他连喝了七天溪水，劝不动就别手软。",
              "choices": [
                {
                  "choice_id": "c_herb_pressured_extra",
                  "label": "【说服 DC 14】「老守堂人三年前到底在山里干了什么？你不说，这村子照样熬不过冬天。」",
                  "check": {
                    "stat": "persuasion",
                    "dc": 14,
                    "success_node": "herb_03_trust_confession",
                    "fail_node": "herb_end"
                  }
                },
                {
                  "choice_id": "c_herb_pressured_finish",
                  "label": "不再多言，转身前往东溪试验田",
                  "next_node": "herb_end"
                }
              ]
            },
            "herb_03_guarded_end": {
              "speaker": "npc.herbalist",
              "mood": "guarded",
              "set_flags": [
                "flag_marta_guarded"
              ],
              "text": "话不投机。东溪试验田那边已经吵翻天了，老佃农托尔芬拎着镰刀谁也不让近身。你既是守门人，先去把东溪的疯子拦下来，再回来跟我谈账。",
              "choices": [
                {
                  "choice_id": "c_herb_guarded_finish",
                  "label": "提灯转向东溪试验田",
                  "next_node": "herb_end"
                }
              ]
            },
            "herb_end": {
              "speaker": "ally.spirit_warden",
              "mood": "cold",
              "text": "东溪岸边的麦茬地里正涌出极重的污秽气息——不只是发狂的乡民，还有从紫泥里爬出来的秽物。握紧武器，试验田就在前方。",
              "scene_end": {
                "summary": "草药师交涉结束：依据证据链与态度，玩家可能已掌握『紫液遇火爆燃』、『冬草棚高路绕犬』及『奥尔德里克三年前深夜提锹』等关键筹码。",
                "next_scene": "dlg_03_harvest_creek_prebattle"
              }
            }
          }
        },
        {
          "scene_id": "dlg_03_harvest_creek_prebattle",
          "title": "03 · 东溪试验田战前对峙（衔接 encounter.harvest_creek）",
          "location_id": "encounter.harvest_creek",
          "location_name": "东溪 · 收割后的试验田",
          "recommended_clues": [
            "02B",
            "03"
          ],
          "start_node": "creek_01",
          "nodes": {
            "creek_01": {
              "speaker": "env.narrator",
              "mood": "tense",
              "text": "夕照沉下东溪浅滩，收割过半的麦田遍地是干燥金黄的麦茬，与三段幽冷溪湾交错相连。老佃农托尔芬死死攥着一把锈口长镰拦在麦陇正中，眼白布满暗紫血丝；东南田埂另一名帮工正提着木叉包抄过来。而在北侧涉水浅口处，一团脊背结满紫黑硬壳的臃肿泥怪正鼓动囊袋，朝干麦地上滴落粘稠紫液。",
              "choices": [
                {
                  "choice_id": "c_creek_listen",
                  "label": "稳住脚步，听清失心农夫的嘶吼",
                  "next_node": "creek_02"
                }
              ]
            },
            "creek_02": {
              "speaker": "enemy.crazed_farmer",
              "mood": "frenzied",
              "text": "滚出麦陇！！这三亩是要交冬税的！水有点苦怎么了？苦水也能解渴……再不割完，今晚落了霜，一家老小喝西北风吗！别拿灯照我——你们和教堂里那个老骗子是一伙的！",
              "choices": [
                {
                  "choice_id": "c_creek_wake_torfin",
                  "label": "【需线索 02B · 说服 DC 12】呼喊托尔芬的名字，点破溪水已毒并指向背后的污液喷吐者",
                  "requires_clues": [
                    "02B"
                  ],
                  "check": {
                    "stat": "persuasion",
                    "dc": 12,
                    "success_node": "creek_03_lucid_flash",
                    "fail_node": "creek_03_frenzy_rise"
                  }
                },
                {
                  "choice_id": "c_creek_read_elements",
                  "label": "【誓约感应 DC 11】与守誓之灵迅速判读地形：水洼、干麦茬与暗紫污液的连锁反应",
                  "check": {
                    "stat": "oath_sense",
                    "dc": 11,
                    "success_node": "creek_03_tactical_read",
                    "fail_node": "creek_03_tactical_hazy"
                  }
                },
                {
                  "choice_id": "c_creek_engage_direct",
                  "label": "他已听不进人话——立刻压低身形，先手截断污液喷吐者",
                  "next_node": "creek_03_direct"
                }
              ]
            },
            "creek_03_lucid_flash": {
              "speaker": "enemy.crazed_farmer",
              "mood": "anguished",
              "set_flags": [
                "flag_torfin_lucid_moment",
                "flag_heard_aldric_blamed"
              ],
              "text": "（托尔芬举镰的手猛地一僵，嘴角溢出一口暗紫苦水，眼神短暂闪过一丝凄惶）……水、水是苦的……可奥尔德里克说今年没事……别烧麦子……求你别烧……（北侧污液喷吐者骤然发出尖啸，紫雾一卷，他眼中清明瞬间熄灭！）",
              "choices": [
                {
                  "choice_id": "c_creek_after_lucid",
                  "label": "「先敲晕失心者，把那只污液喷吐者拆干净！」",
                  "next_node": "creek_04_spitter"
                }
              ]
            },
            "creek_03_frenzy_rise": {
              "speaker": "enemy.crazed_farmer",
              "mood": "frenzied",
              "set_flags": [
                "flag_torfin_hostile"
              ],
              "text": "闭嘴！谁敢说东溪的水有毒，就是想把麦子贱价收走！镰刀认人不认理——踏进田埂半步，我就斩断你的腿！",
              "choices": [
                {
                  "choice_id": "c_creek_after_frenzy",
                  "label": "举灯架开镰风，准备迎战",
                  "next_node": "creek_04_spitter"
                }
              ]
            },
            "creek_03_tactical_read": {
              "speaker": "ally.spirit_warden",
              "mood": "tactical",
              "set_flags": [
                "flag_tactical_element_brief"
              ],
              "text": "看清这块田的地势：三段浅溪相连，我的**水龙**能冲淡地表紫液、把失心农夫推回水里，再用**连锁闪电**顺水导电；你的**火球**一旦砸进紫液或干枯麦茬，整片暗紫污液会瞬间爆燃——切记别让队友踩在紫水里！另外，那两把长镰极快，切忌在近战贴身时草率抽身，免得吃他们的借机挥砍。",
              "choices": [
                {
                  "choice_id": "c_creek_after_tactical",
                  "label": "「明白。水雷控场，火球引爆污液——开战！」",
                  "next_node": "creek_04_spitter"
                }
              ]
            },
            "creek_03_tactical_hazy": {
              "speaker": "ally.spirit_warden",
              "mood": "tense",
              "text": "暗紫瘴气太浓，水脉轮廓发糊。小心北岸那只泥怪——它先抛紫液挂「污痕」，再接暗影抽击；农夫手里的镰刀出招比常人快得多，脱离贴身时提防反手挥砍！",
              "choices": [
                {
                  "choice_id": "c_creek_after_hazy",
                  "label": "「随机应变，先护住阵脚！」",
                  "next_node": "creek_04_spitter"
                }
              ]
            },
            "creek_03_direct": {
              "speaker": "hero.protagonist",
              "mood": "cold",
              "text": "（抬手引动油灯暖焰与寒溪水气）说不通的执念，只能先打落手里的铁镰。守誓之灵，盯紧北岸溪湾那只喷吐者。",
              "choices": [
                {
                  "choice_id": "c_creek_after_direct",
                  "label": "踏入东溪试验田",
                  "next_node": "creek_04_spitter"
                }
              ]
            },
            "creek_04_spitter": {
              "speaker": "enemy.ooze_spitter",
              "mood": "hostile",
              "text": "（囊袋剧烈鼓胀，发出湿泥翻涌的沉闷咕噜声。一团冒着紫黑油泡的污液划过田埂，在干枯麦茬边缘炸开——遭遇战一触即发！）",
              "scene_end": {
                "summary": "战前对峙收束，直接切入 Unity 实战遭遇战 `encounter.harvest_creek`（守门人 + 守誓之灵 vs 失心农夫 ×2 + 污液喷吐者 ×1）。试玩模式下可继续前往第四段体验战后溯源与教堂终局抉择。",
                "trigger_encounter": "encounter.harvest_creek",
                "next_scene": "dlg_04_church_and_shard_epilogue"
              }
            }
          }
        },
        {
          "scene_id": "dlg_04_church_and_shard_epilogue",
          "title": "04 · 裂岩洼真相与木教堂室内终局抉择",
          "location_id": "church_01",
          "location_name": "05 裂岩洼 → 06 教堂后坡 → church_01 陡顶木教堂室内",
          "recommended_clues": [
            "05",
            "R4"
          ],
          "start_node": "ep_01",
          "nodes": {
            "ep_01": {
              "speaker": "env.narrator",
              "mood": "atmospheric",
              "text": "压制东溪试验田后，你穿过湿石缺口抵达东北深林的裂岩洼（05）——亲眼证实岩壁上方泉眼仍清，唯有水流冲过岩台裂纹里的暗紫碎片才变作毒水。随后你沿西侧山肩绕至教堂后坡（06）：整座桦坡村与东溪紫线第一次完整落在同一幅暮色里。此刻，你推开了陡顶木教堂（church_01）沉重的松木门。",
              "choices": [
                {
                  "choice_id": "c_ep_enter",
                  "label": "步入阴冷的礼拜堂，走向祭坛前的身影",
                  "next_node": "ep_02"
                }
              ]
            },
            "ep_02": {
              "speaker": "npc.chapel_keeper",
              "mood": "evasive",
              "text": "（老守堂人奥尔德里克坐在半盏油灯旁，枯瘦的手指不停捻着铜钥匙串）……愿旧约护佑远道而来的守门人。东院的事我都听说了，入秋霜重、山泉泛浊，年景不好罢了。教堂的门一直开着，只是今年没人愿往坡上走。你辛苦一趟，若无别事，不妨在农院歇一宿便下山吧。",
              "choices": [
                {
                  "choice_id": "c_ep_full_evidence",
                  "label": "【需线索 05 + R4，且知晓玛尔塔证词】将裂岩洼紫泥样本拍在讲台：「上清下紫，嵌石碎片，三年前雪夜你提锹进林——还要继续背祷词吗？」",
                  "requires_clues": [
                    "05",
                    "R4"
                  ],
                  "requires_flags": [
                    "flag_know_aldric_spade"
                  ],
                  "set_flags": [
                    "flag_aldric_crushed_by_evidence"
                  ],
                  "next_node": "ep_04_aldric_confession"
                },
                {
                  "choice_id": "c_ep_present_shard",
                  "label": "【需线索 05】「裂岩洼上方泉眼是清的，水冲过石缝里那枚暗紫碎片才变黑。那东西不是石头里自己长出来的。」",
                  "requires_clues": [
                    "05"
                  ],
                  "next_node": "ep_03_shard_pressure"
                },
                {
                  "choice_id": "c_ep_search_altar",
                  "label": "【观察 DC 13】绕过他的视线，留意祭坛后方松动发空的木地板",
                  "check": {
                    "stat": "observation",
                    "dc": 13,
                    "success_node": "ep_03_altar_covenant_found",
                    "fail_node": "ep_03_altar_fail"
                  }
                },
                {
                  "choice_id": "c_ep_invoke_torfin",
                  "label": "【说服 DC 12】「东溪麦田的托尔芬喝了七天紫水，疯了前还在喊你骗了他。你打算瞒到全村冻死？」",
                  "check": {
                    "stat": "persuasion",
                    "dc": 12,
                    "success_node": "ep_04_aldric_confession",
                    "fail_node": "ep_03_aldric_stubborn"
                  }
                }
              ]
            },
            "ep_03_shard_pressure": {
              "speaker": "npc.chapel_keeper",
              "mood": "panicked",
              "text": "（钥匙串『哗啦』一声掉在松木长椅上，他脸色惨白）你……你真的下到裂岩洼底去了？我当年明明把那块干岩缝封得死死的，三场冬雪都没漏过水……怎么会偏偏在今年秋天裂开……",
              "choices": [
                {
                  "choice_id": "c_ep_shard_to_confess",
                  "label": "「谁交给你的？换了什么价码？一字不漏说清楚。」",
                  "next_node": "ep_04_aldric_confession"
                }
              ]
            },
            "ep_03_altar_covenant_found": {
              "speaker": "env.narrator",
              "mood": "clue",
              "grant_clues": [
                "prop_church01_altar_covenant"
              ],
              "set_flags": [
                "flag_found_tax_covenant"
              ],
              "text": "你用靴尖拨开祭坛底脚的松木暗板，抽出一张盖着残缺灰蜡印的羊皮契书——《三年前免冬税封口契》。契末颤抖的朱砂小字格外刺眼：『秘埋东北折沟干岩，不可见水，不可见火，不可告知守门人。』",
              "choices": [
                {
                  "choice_id": "c_ep_covenant_to_confess",
                  "label": "把免税契摊在油灯下：「现在你不用编理由了。」",
                  "next_node": "ep_04_aldric_confession"
                }
              ]
            },
            "ep_03_altar_fail": {
              "speaker": "npc.chapel_keeper",
              "mood": "guarded",
              "text": "（他抢先一步挡在祭坛前）礼拜堂圣所岂容外人乱翻！守门人，我敬你按旧誓巡境，但请守住分寸。",
              "choices": [
                {
                  "choice_id": "c_ep_altar_fail_shard",
                  "label": "【需线索 05】直接摊开裂岩洼魔力碎片的实证",
                  "requires_clues": [
                    "05"
                  ],
                  "next_node": "ep_03_shard_pressure"
                },
                {
                  "choice_id": "c_ep_altar_fail_spirit",
                  "label": "让守誓之灵释放旧誓威压，逼他交底",
                  "next_node": "ep_03_spirit_intervene"
                }
              ]
            },
            "ep_03_aldric_stubborn": {
              "speaker": "npc.chapel_keeper",
              "mood": "guilty",
              "text": "托尔芬是自己贪那三亩冬麦不肯停手！我……我守着这二十八口人活过三年寒冬，难道也有错吗？！",
              "choices": [
                {
                  "choice_id": "c_ep_stubborn_shard",
                  "label": "【需线索 05】「活过三年寒冬，代价就是把那枚碎片埋在全村水源上头？」",
                  "requires_clues": [
                    "05"
                  ],
                  "next_node": "ep_03_shard_pressure"
                },
                {
                  "choice_id": "c_ep_stubborn_spirit",
                  "label": "让守誓之灵揭破祭坛下溢出的旧封余气",
                  "next_node": "ep_03_spirit_intervene"
                }
              ]
            },
            "ep_03_spirit_intervene": {
              "speaker": "ally.spirit_warden",
              "mood": "grim",
              "text": "（油灯骤然拉长蓝青冷焰，照得木壁嗡鸣）老朽，你祭坛木板下压着的灰蜡契正在发臭。它与东北深林那枚碎石同源——皆出自远方被盗破的旧封。再撒半句谎，旧誓便先清算你这间木堂。",
              "choices": [
                {
                  "choice_id": "c_ep_spirit_to_confess",
                  "label": "听奥尔德里克说出全部真相",
                  "next_node": "ep_04_aldric_confession"
                }
              ]
            },
            "ep_04_aldric_confession": {
              "speaker": "npc.chapel_keeper",
              "mood": "broken",
              "set_flags": [
                "flag_aldric_confessed_full"
              ],
              "text": "（他颓然跌回长椅，声音像漏风的风箱）三年前那场封雪压垮了桦坡村半个谷仓，开春前得饿死一半人。就在那晚，北边大教区逃下来一名浑身是血的司铎，怀里抱着一口裂开的铅匣……他说封着古老灾厄的典籍出了破口，这枚崩落的碎片带不回主堂。只要我把它秘埋在东北折沟干岩里、立誓永不外泄，他就替桦坡村勾销三年冬税。我签了……我以为干岩能压它一辈子，谁料今夏山洪劈开了石缝……",
              "choices": [
                {
                  "choice_id": "c_ep_to_warden_verdict",
                  "label": "转向守誓之灵，商定如何处置裂岩洼碎片与这笔旧账",
                  "next_node": "ep_05_final_deliberation"
                }
              ]
            },
            "ep_05_final_deliberation": {
              "speaker": "ally.spirit_warden",
              "mood": "solemn",
              "text": "真相已齐。裂岩洼里只是一枚崩落残片，真正的破封灾祸正在北境更深处蔓延。但在离开桦坡村之前，你必须给这片山谷和这枚碎片一个了断——每种了断，都有它的价码。",
              "choices": [
                {
                  "choice_id": "c_ending_expose",
                  "label": "【结局 A · 破缄清源】起出碎片封入铁匣带走，当众公开免税旧账，让村民自己决定村庄的命运",
                  "set_flags": [
                    "flag_ending_expose_and_extract"
                  ],
                  "next_node": "end_expose_and_extract"
                },
                {
                  "choice_id": "c_ending_bear",
                  "label": "【结局 B · 以身承印】不掀翻村子最后的安稳——以守门人契印亲手承接碎片余煞，独扛代价离村北上",
                  "set_flags": [
                    "flag_ending_bear_the_stain"
                  ],
                  "next_node": "end_bear_the_stain"
                },
                {
                  "choice_id": "c_ending_dam",
                  "label": "【结局 C · 暂封缓图】连夜筑石坝改道东溪避开牲口院，暂留碎片原位、只记账备案，先保村子活过今冬",
                  "set_flags": [
                    "flag_ending_dam_and_delay"
                  ],
                  "next_node": "end_dam_and_delay"
                }
              ]
            },
            "end_expose_and_extract": {
              "speaker": "env.narrator",
              "mood": "ending",
              "text": "你在夜雾落透前撬出裂岩洼的暗紫碎片，用浸透冷溪水的旧约麻布裹进铁匣；回村后，你将那纸免税封口契拍在了共用农院的石磨上。七日后，东溪水色渐清，玛尔塔保住了昏迷醒来的托尔芬与冬前牧群。但木教堂的钟彻底哑了，老守堂人被村人锁在冷院里；而在更北的官道上，领地教会的审计骑兵已开始打听一名提暖油灯的守门人。",
              "scene_end": {
                "ending_id": "ENDING_A_EXPOSE",
                "ending_title": "结局 A · 破缄清源",
                "summary": "东溪彻底断源转清，真相公之于众；代价是桦坡村内部信任撕裂，旧教会追查线提前锁定主角。下一章钩子：携带铁匣北上，追查三年前司铎逃亡路线与主封印失窃案。"
              }
            },
            "end_bear_the_stain": {
              "speaker": "env.narrator",
              "mood": "ending",
              "text": "你独自回到裂岩洼，按守誓之灵低声诵出的古约，将掌心按上冰冷刺骨的紫黑裂纹。碎片在你指间碎作暗灰，沉重的污秽顺着血脉沉入右臂契印，留下一道永不褪色的深李紫纹。次日清晨，东溪重归清亮，奥尔德里克颤抖着向你交出司铎遗留的北境路线图；桦坡村安稳迎来初雪，无人知晓那晚谁替二十八口人接下了这笔旧账——只有守誓之灵在灯影里轻叹：『第一道契痕已刻下，前面还有更深的渊。』",
              "scene_end": {
                "ending_id": "ENDING_B_BEAR",
                "ending_title": "结局 B · 以身承印",
                "summary": "桦坡村与村民安稳过冬、免遭封村与内乱；代价是主角以活体容器之身染下第一道暗紫契痕（解锁后续章节异化/力量共鸣支线）。下一章钩子：循契痕共鸣与司铎路线图，追踪下一处破封余孽。"
              }
            },
            "end_dam_and_delay": {
              "speaker": "env.narrator",
              "mood": "ending",
              "text": "你没有冒险撬动那枚来路不明的碎片。在玛尔塔与老守堂人罕见的沉默配合下，村中壮劳连夜在饮水滩上端垒起一道泥石改道坝，将染紫的东溪支流引离牲口院与试验田。牲口保住了，冬税如期交齐，桦坡村看似逃过一劫。可当你清晨回望教堂后坡时，东北云杉林里那块深李紫斑仿佛又往岩脊外扩了一指——你心里清楚，被石坝挡住的账，总会在更冷的冬天连本带利翻回来。",
              "scene_end": {
                "ending_id": "ENDING_C_DAM",
                "ending_title": "结局 C · 暂封缓图",
                "summary": "短期保住越冬牧群与村庄秩序、无人因封口契反目；代价是碎片仍留深林持续扩渗，后续章节返回或北境局势恶化时将触发连锁反噬。下一章钩子：带着样本与奥尔德里克提供的教会暗记北上求援查源。"
              }
            }
          }
        }
      ]
    }
  },
  {
    "name": "黑砧矿镇与断桥冶坊",
    "light": "深秋暮色 · 初雪煤灰（左侧西坡生活区冷青暖灯，中部百米深矿坑幽蓝雾气，右侧绝壁加工区与主高炉赤红熔渣与热浪白雾）",
    "size": [
      1000.0,
      650.0
    ],
    "sites": [
      {
        "site_id": "01",
        "name": "冻辙驿口",
        "zone_label": "01 / 18 · 西坡生活区 (44m)",
        "blender_xy": [
          92.5,
          80.0
        ],
        "sightline_rule": "南谷初雪驿道仰望左梯田镇灯、中深谷雾坑与东绝壁红炉",
        "environment_narrative": "初雪覆住南谷冻硬的车辙。站在入镇木牌坊下抬头，左坡是层层亮起暖灯的矿工屋脊，中间陷进深不见底的冷蓝矿坑，右侧东崖百米高处则喷吐着刺目的赤红炉烟。",
        "field_note_summary": "第二章开场视觉总览点：一眼读懂左生活、中深坑、右加工 185m 纵深格局。",
        "linked_clues": [],
        "linked_npcs": [
          "hero.protagonist",
          "ally.spirit_warden"
        ],
        "elevation": 44
      },
      {
        "site_id": "02",
        "name": "煤灰旅驿前庭",
        "zone_label": "02 / 18 · 西坡生活区 (58m)",
        "blender_xy": [
          192.5,
          152.5
        ],
        "sightline_rule": "暖黄旅驿窗灯与冰封运铅板车同框",
        "environment_narrative": "旅驿暖黄油灯把结冰石阶照得发亮。庭院角落封存三年的运铅板车底，压出厚壁无税铅匣的深槽。",
        "field_note_summary": "结识掌柜布兰娜，取得线索 C2_01 坐实铅匣出处。",
        "linked_clues": [
          "C2_01"
        ],
        "linked_npcs": [
          "npc.innkeeper_brenna",
          "npc.miner_henrik"
        ],
        "elevation": 58
      },
      {
        "site_id": "03",
        "name": "检铅局称台",
        "zone_label": "03 / 18 · 西坡生活区 (76m)",
        "blender_xy": [
          267.5,
          242.5
        ],
        "sightline_rule": "领主石秤台直面中部百米深矿坑与对岸高炉",
        "environment_narrative": "领主大石秤台建在西坡崖缘，低头便是深陷谷底的三号矿井，书吏科文正慌乱地在石窗后焚烧红蜡旧纸。",
        "field_note_summary": "进入 office_assay_02 获取公账/红蜡暗账（C2_02A/B）与悬崖绞盘钥匙。",
        "linked_clues": [
          "C2_02A",
          "C2_02B"
        ],
        "linked_npcs": [
          "npc.clerk_corvin"
        ],
        "elevation": 76
      },
      {
        "site_id": "04",
        "name": "灰烬礼拜堂坡",
        "zone_label": "04 / 18 · 西坡生活区 (98m)",
        "blender_xy": [
          147.5,
          382.5
        ],
        "sightline_rule": "十三座无名木牌新坟高踞西坡俯瞰整片矿工屋脊",
        "environment_narrative": "西坡高台上立着十三根熏黑无名木桩，最小土堆前系着半截锻坊学徒铜铃，俯瞰下方整片生活镇。",
        "field_note_summary": "结识守墓修女玛伦，取得十三无名葬碑线索 C2_03。",
        "linked_clues": [
          "C2_03"
        ],
        "linked_npcs": [
          "npc.sister_maren"
        ],
        "elevation": 98
      },
      {
        "site_id": "05",
        "name": "悬崖绞盘塔",
        "zone_label": "05 / 18 · 西坡制高崖 (114m)",
        "blender_xy": [
          297.5,
          485.0
        ],
        "sightline_rule": "高空矿运钢索凌空横跨百米深矿坑直抵东崖加工台",
        "environment_narrative": "西北崖顶的木石绞盘塔架出两道腕粗钢索：一条通往北崖哨钟台，一条斜跨百米深坑直抵东崖加工区。",
        "field_note_summary": "高路智取渡坑枢纽，并查获教廷封锁密令 C2_05。",
        "linked_clues": [
          "C2_05"
        ],
        "linked_zones": [
          "M3",
          "R5"
        ],
        "elevation": 114
      },
      {
        "site_id": "06",
        "name": "西崖断桥拱头",
        "zone_label": "06 / 18 · 中部矿区西缘 (64m)",
        "blender_xy": [
          367.5,
          267.5
        ],
        "sightline_rule": "炸毁青石断拱悬于 45m 深矿底之上，露出黑硝爆破切口",
        "environment_narrative": "跨越整片矿坑的青石拱桥在半空齐齐折断，脚下四十五米便是白雾缭绕的深坑矿底，桥洞内侧满是火油黑硝爆破痕。",
        "field_note_summary": "坐实人为炸桥铁证 C2_04，老矿头亨里克在此指引渡坑路线。",
        "linked_clues": [
          "C2_04"
        ],
        "linked_npcs": [
          "npc.miner_henrik"
        ],
        "elevation": 64
      },
      {
        "site_id": "07",
        "name": "冰砧沉箱渡",
        "zone_label": "07 / 18 · 中部矿区谷底 (14m)",
        "blender_xy": [
          482.5,
          107.5
        ],
        "sightline_rule": "全图最低洼薄冰河滩，冰层下冻着翻覆运铅矿车",
        "environment_narrative": "从西坡急坠至 14m 谷底，幽蓝薄冰覆盖冻河浅滩，冰层下冻结着当年坠落的铅锭矿车与锁链。",
        "field_note_summary": "低谷硬闯路线，触发遭遇战 E1「冰渡伏击」（ThinIce + Water + 闪电战术）。",
        "linked_clues": [],
        "linked_zones": [
          "M2",
          "R6"
        ],
        "elevation": 13
      },
      {
        "site_id": "08",
        "name": "露天阶梯矿坑",
        "zone_label": "08 / 18 · 中部矿区台阶 (28m)",
        "blender_xy": [
          437.5,
          217.5
        ],
        "sightline_rule": "层层螺旋下降的露天采矿石阶环绕深井谷底",
        "environment_narrative": "宽阔的露天铅矿采掘台阶像巨型斗兽场般层层下沉，弃置矿车与冰柱挂满岩壁，抬头四周皆是百米绝壁。",
        "field_note_summary": "中部深坑核心纵深战场（M4 巡逻队），连接西崖下坑道与三号深井。",
        "linked_clues": [],
        "linked_zones": [
          "M4",
          "R7"
        ],
        "elevation": 28
      },
      {
        "site_id": "09",
        "name": "三号深井主矿口",
        "zone_label": "09 / 18 · 中部矿区坑心 (18m)",
        "blender_xy": [
          507.5,
          305.0
        ],
        "sightline_rule": "全图正中央耸立的巨型木石井架，通风井铁栅被从外焊死",
        "environment_narrative": "全图地理正中央耸立着三号深井巨型木质井架，井口铁栅被蛮力从里侧掰弯，通风井却从外侧焊死了教廷铅封铁楔。",
        "field_note_summary": "进入 mine_shaft_05 拿到活埋灭口铁证 C2_07。",
        "linked_clues": [
          "C2_07"
        ],
        "linked_zones": [
          "M5"
        ],
        "elevation": 18
      },
      {
        "site_id": "10",
        "name": "北坑塌方冤魂冢",
        "zone_label": "10 / 18 · 中部矿区北壁 (34m)",
        "blender_xy": [
          572.5,
          410.0
        ],
        "sightline_rule": "十三盏风雪不灭的矿工铜灯排在焦黑塌方岩壁下",
        "environment_narrative": "三号深井北壁塌方形成的死巷凹坑里，十三盏早已烧干灯油的旧铜矿灯在飞雪中固执地燃着暗红火苗。",
        "field_note_summary": "隐藏精英战 E3「矿井怨熔体」，战后拾得真结局关键物「安雅的焦黑铁哨」（C2_08）。",
        "linked_clues": [
          "C2_08"
        ],
        "linked_zones": [
          "M6"
        ],
        "elevation": 34
      },
      {
        "site_id": "11",
        "name": "东崖提升矿轨",
        "zone_label": "11 / 18 · 矿区→加工区斜坡 (56m)",
        "blender_xy": [
          617.5,
          237.5
        ],
        "sightline_rule": "陡峭斜坡矿车提升轨道将谷底原矿拉上东侧加工悬崖",
        "environment_narrative": "三十五度倾角的钢木提升轨从坑底笔直爬上东崖，生锈铁链拖着半载原矿停在半坡，标志着由『采掘』迈入『冶炼加工』。",
        "field_note_summary": "中部矿坑攀爬至东侧加工区的主动脉，含补给点 R8。",
        "linked_clues": [],
        "linked_zones": [
          "R8"
        ],
        "elevation": 55
      },
      {
        "site_id": "12",
        "name": "东桥头路障关",
        "zone_label": "12 / 18 · 东崖加工区门户 (84m)",
        "blender_xy": [
          682.5,
          287.5
        ],
        "sightline_rule": "倒扣矿车与炽红铁链扼守崖口，俯瞰中部整片深坑",
        "environment_narrative": "踏上 84m 高的东崖崖缘，三辆倒扣铁皮矿车与烧红铁链封死路口，脚下滚落的灯油桶在雪地里泛着黑光。",
        "field_note_summary": "加工区第一道防线，触发遭遇战 E2「路障清剿」（LampOil 连锁引爆）。",
        "linked_clues": [],
        "linked_zones": [
          "M7",
          "R9"
        ],
        "elevation": 84
      },
      {
        "site_id": "13",
        "name": "选矿洗槽与油库",
        "zone_label": "13 / 18 · 东崖加工区 (104m)",
        "blender_xy": [
          752.5,
          167.5
        ],
        "sightline_rule": "高架洗矿溜槽与下方黑亮灯油蓄槽形成双层工业战场",
        "environment_narrative": "碎矿机架与木质洗矿溜槽层层叠叠，上层栈道通往水力锻坊，下层石沟淌着黏稠黑亮的精炼灯油。",
        "field_note_summary": "双层立体工业战场（M8），可采集精炼纯铅 R10。",
        "linked_clues": [],
        "linked_zones": [
          "M8",
          "R10"
        ],
        "elevation": 104
      },
      {
        "site_id": "14",
        "name": "水力大锻坊闸口",
        "zone_label": "14 / 18 · 东崖加工区 (116m)",
        "blender_xy": [
          827.5,
          247.5
        ],
        "sightline_rule": "依托东崖跌水运转的巨型水轮与滚烫淬火白雾交织",
        "environment_narrative": "八米高的水轮挂满冰凌，锻坊淬火槽涌出的滚水却在崖台蒸出大片白雾，冰火在门口剧烈撕扯。",
        "field_note_summary": "进入 forge_watermill_04 查获三年前铅匣铸模（C2_06）与干冰淬火盐 R11。",
        "linked_clues": [
          "C2_06"
        ],
        "linked_zones": [
          "M9",
          "R11"
        ],
        "elevation": 116
      },
      {
        "site_id": "15",
        "name": "熔渣倾泻卸料崖",
        "zone_label": "15 / 18 · 东崖余烬绝壁 (138m)",
        "blender_xy": [
          772.5,
          370.0
        ],
        "sightline_rule": "赤红熔渣顺百米峭壁倾泻入中部矿坑，蒸腾漫天白雾",
        "environment_narrative": "高炉排出的炽红熔渣沿石槽直坠百米下的中部矿坑，冷雪与赤岩相撞爆出震撼的白色蒸汽瀑布。",
        "field_note_summary": "正式踏入暴怒罪主热辐射核心区（MoltenSlag 地表），直通高炉前庭。",
        "linked_clues": [],
        "linked_zones": [
          "M10"
        ],
        "elevation": 138
      },
      {
        "site_id": "16",
        "name": "炉前审判广场",
        "zone_label": "16 / 18 · 东崖高炉前庭 (166m)",
        "blender_xy": [
          857.5,
          440.0
        ],
        "sightline_rule": "两排烧红铁砧夹道，广场铁柱锁着元凶教廷审计官",
        "environment_narrative": "海拔 166m 的玄武岩广场两侧竖着烧红铁砧，银袍残破的审计官范德维尔被粗铁链反吊在炉门前。",
        "field_note_summary": "当面审讯元凶逼出大教区封口总令（C2_09），并定夺其生死。",
        "linked_clues": [
          "C2_09"
        ],
        "linked_npcs": [
          "npc.inquisitor_vandeveer"
        ],
        "elevation": 166
      },
      {
        "site_id": "17",
        "name": "黑砧主高炉殿",
        "zone_label": "17 / 18 · 东崖最高峰 (192m)",
        "blender_xy": [
          907.5,
          537.5
        ],
        "sightline_rule": "矗立在 192m 玄武岩绝壁之巅的巨型黑石高炉，火星蔽日",
        "environment_narrative": "整座铁骨岭最高绝壁上矗立着黑砧主高炉，格伦瓦尔德高举烧红巨锤立于断裂黑砧之前，俯视下方 180 米深的矿坑与全镇。",
        "field_note_summary": "第二章终极双阶段 Boss 战 E4「暴怒罪子 · 格伦瓦尔德」。",
        "linked_clues": [],
        "linked_npcs": [
          "boss.wrath_grimwald"
        ],
        "elevation": 192
      },
      {
        "site_id": "18",
        "name": "北崖哨钟全景台",
        "zone_label": "18 / 18 · 北崖绝壁 (168m)",
        "blender_xy": [
          535.0,
          567.5
        ],
        "sightline_rule": "踞于 168m 北崖绝壁俯瞰左生活、中深坑、右高炉三重纵深",
        "environment_narrative": "站在正北绝壁风雪钟楼遗址向南望去：左是冷青灯火的生活镇，中是深陷百米的露天矿坑与断桥，右是余烬渐熄的巨型高炉。",
        "field_note_summary": "呼应第一章 06 教堂后坡，于此结算第二章四条命运结局并拾取旧誓铃碎片 R12。",
        "linked_clues": [],
        "linked_zones": [
          "R12"
        ],
        "elevation": 168
      }
    ],
    "clues": [
      {
        "clue_id": "C2_01",
        "title": "运铅板车 · 无税铅匣拓印",
        "site_id": "02",
        "locked": true
      },
      {
        "clue_id": "C2_02A",
        "title": "检铅局公账（雪崩停产伪记）",
        "site_id": "03",
        "locked": true
      },
      {
        "clue_id": "C2_02B",
        "title": "红蜡暗账（教廷密匣三口签收单）",
        "site_id": "03",
        "locked": true
      },
      {
        "clue_id": "C2_03",
        "title": "灰烬礼拜堂 · 十三无名葬碑与铜铃",
        "site_id": "04",
        "locked": true
      },
      {
        "clue_id": "C2_04",
        "title": "断桥内侧 · 教廷黑硝火油爆破痕",
        "site_id": "06",
        "locked": true
      },
      {
        "clue_id": "C2_05",
        "title": "绞盘塔密令（严禁东岸生还者过河）",
        "site_id": "05",
        "locked": true
      },
      {
        "clue_id": "C2_06",
        "title": "水力锻坊 · 砸裂的铅匣铁模",
        "site_id": "14",
        "locked": true
      },
      {
        "clue_id": "C2_07",
        "title": "三号深井 · 外部焊死的教廷铅封铁楔",
        "site_id": "09",
        "locked": true
      },
      {
        "clue_id": "C2_08",
        "title": "安雅的焦黑铁哨（真结局关键物）",
        "site_id": "10",
        "locked": true
      },
      {
        "clue_id": "C2_09",
        "title": "范德维尔怀中 · 北境大教区封口总令",
        "site_id": "16",
        "locked": true
      }
    ],
    "chain": [
      {
        "step": 1,
        "stage_id": "ch2_lead_seal_trail",
        "site_id": "02",
        "clue_ids": [
          "C2_01"
        ],
        "question": "桦坡村那口裂开的封缄铅匣，真是黑砧矿镇铸的吗？",
        "evidence": "西坡煤灰旅驿院角封存三年的运铅板车底，压着无税厚壁铅匣的深槽拓印（C2_01）。",
        "deduction": "铅匣确系黑砧出品，必须去中层台地的检铅局查明三年前那批秘单。"
      },
      {
        "step": 2,
        "stage_id": "ch2_double_ledgers",
        "site_id": "03",
        "clue_ids": [
          "C2_02A",
          "C2_02B"
        ],
        "question": "公账写着雪崩停产，为何暗账却有教廷密匣签收？",
        "evidence": "检铅局桌面公账将冬月初九记作“雪崩毁桥”，红蜡暗账夹层却写明教廷审计官范德维尔提走三口镇匣并免税封口。",
        "deduction": "三年前的断桥与矿难绝非单纯天灾，教廷审计官直接插手了此事。"
      },
      {
        "step": 3,
        "stage_id": "ch2_thirteen_graves",
        "site_id": "04",
        "clue_ids": [
          "C2_03"
        ],
        "question": "西坡灰烬礼拜堂高处的十三座无名新坟埋着谁？",
        "evidence": "十三块无名木牌统刻冬月初十封雪夜，最小一座挂着老铁匠独女安雅的铜铃（C2_03）。",
        "deduction": "三号深井当年死了十三名无辜者，且连铁匠女儿也没能幸免。"
      },
      {
        "step": 4,
        "stage_id": "ch2_sabotaged_bridge_and_winch",
        "site_id": "06",
        "secondary_site_id": "05",
        "clue_ids": [
          "C2_04",
          "C2_05"
        ],
        "question": "主桥是如何断裂的？如何跨越百米深的中部矿谷？",
        "evidence": "西崖断桥拱头（06）内侧满是定向火油黑硝爆破痕（C2_04）；西北悬崖绞盘塔（05）藏着『严禁东岸生还者过河』的教廷密令（C2_05），重启钢索可凌空跨越矿坑，也可硬闯谷底薄冰渡（07 · E1）。",
        "deduction": "主桥是审计官撤离时亲手炸断；玩家可在『高空绞盘索道』与『谷底深坑强渡』间立体择路。"
      },
      {
        "step": 5,
        "stage_id": "ch2_central_shaft_murder",
        "site_id": "09",
        "clue_ids": [
          "C2_07"
        ],
        "question": "位于全图正中央的三号深井矿坑里，当年究竟发生了什么？",
        "evidence": "下至 18m 深的矿坑谷心进入三号深井主矿口（09 / mine_shaft_05），通风竖井竟被外部焊死教廷铅封铁楔（C2_07）。",
        "deduction": "不是瓦斯塌方——是范德维尔为守住破封机密，从外部焊死通风井活埋了井下十三人。"
      },
      {
        "step": 6,
        "stage_id": "ch2_anyas_whistle",
        "site_id": "10",
        "clue_ids": [
          "C2_08"
        ],
        "question": "能否在深坑北壁找到唤回暴怒罪子最后清明的契机？",
        "evidence": "深入北坑塌方冤魂冢（10），击败精英「矿井怨熔体」（E3），在十三盏不灭铜灯下拾回女儿安雅的焦黑铁哨（C2_08）。",
        "deduction": "这枚铁哨是格伦瓦尔德人性残存的唯一锚点，决定能否解锁「折砧安魂」真结局。"
      },
      {
        "step": 7,
        "stage_id": "ch2_east_foundry_molds",
        "site_id": "14",
        "secondary_site_id": "12",
        "clue_ids": [
          "C2_06"
        ],
        "question": "矿材加工区还藏着什么罪证与战术关键？",
        "evidence": "沿东崖提升矿轨突破东桥路障（12 · E2）与洗矿灯油库（13），在水力大锻坊（14 / forge_watermill_04）查获三年前被砸裂的铅匣铁模与家徽（C2_06）。",
        "deduction": "完整物证链彻底闭合：采矿→铸匣→封井→炸桥，每一环皆有实物可证。"
      },
      {
        "step": 8,
        "stage_id": "ch2_furnace_verdict",
        "site_id": "17",
        "secondary_site_id": "18",
        "clue_ids": [
          "C2_09"
        ],
        "question": "攀上 192m 黑砧主高炉绝壁，这笔三年血债该如何清算？",
        "evidence": "在炉前审判广场（16）审讯元凶范德维尔拿到大教区总令（C2_09），于主高炉殿（17）完成暴怒罪子双阶段决战（E4），最后登上 168m 北崖哨钟台（18）俯瞰左镇·中坑·右炉三层全景落幕。",
        "deduction": "在【折砧安魂 / 以身承怒 / 血债炉偿 / 封炉缄口】四条命运中做出抉择。"
      }
    ],
    "interiors": [
      {
        "id": "inn_slag_01",
        "name": "煤灰旅驿",
        "role": "西坡生活区 · 情报枢纽与休整点",
        "blender_xy": [
          167.5,
          127.5
        ],
        "atmosphere": "厚重橡木门隔绝煤灰初雪，暖灯壁炉边聚着压低嗓门的西岸矿工与商旅。"
      },
      {
        "id": "office_assay_02",
        "name": "领主检铅局",
        "role": "西坡中层 · 账册对质与钥匙获取点",
        "blender_xy": [
          242.5,
          220.0
        ],
        "atmosphere": "石砌公署高踞半坡，窗外正对百米深矿坑，暗格里锁着红蜡真账与绞盘钥匙。"
      },
      {
        "id": "chapel_cinder_03",
        "name": "灰烬礼拜堂",
        "role": "西坡高台 · 十三无名坟葬录点",
        "blender_xy": [
          122.5,
          360.0
        ],
        "atmosphere": "覆雪石木礼拜堂，祭坛桌布夹层密密麻麻缝着十三名遇难矿工与安雅的真名。"
      },
      {
        "id": "mine_shaft_05",
        "name": "三号深井矿道",
        "role": "中部矿坑谷心 · 灭口铁楔取证点",
        "blender_xy": [
          532.5,
          282.5
        ],
        "atmosphere": "全图最低洼的潮冷深井巷道，通风竖井口赫然焊着带教廷纹章的铅封铁楔。"
      },
      {
        "id": "forge_watermill_04",
        "name": "水力大锻坊",
        "role": "东崖加工区 · 铅匣模具取证点",
        "blender_xy": [
          857.5,
          222.5
        ],
        "atmosphere": "东崖跌水驱动的巨型锻造大厅，水轮冰凌与滚烫淬火槽蒸腾出漫天白雾。"
      },
      {
        "id": "furnace_blackanvil_06",
        "name": "黑砧主高炉殿",
        "role": "东崖 192m 绝壁 · 暴怒 Boss 室",
        "blender_xy": [
          935.0,
          552.5
        ],
        "atmosphere": "屹立在全图最高绝壁的黑石主高炉，断裂黑砧中央燃着脉动的暴怒罪印。"
      }
    ],
    "encounters": [
      {
        "encounter_id": "encounter.ch2_ice_ford",
        "name": "E1 · 冰砧沉箱渡伏击",
        "site_id": "07",
        "tactical_surfaces": [
          "ThinIce",
          "Water"
        ],
        "summary": "谷底 14m 强渡冰河触发；打破 ThinIce 令重甲敌群坠水挂 Wet，衔接闪电瞬间控场。"
      },
      {
        "encounter_id": "encounter.ch2_mine_wraith",
        "name": "E3 · 北坑冤魂冢 · 矿井怨熔体",
        "site_id": "10",
        "tactical_surfaces": [
          "CinderAsh",
          "MoltenSlag"
        ],
        "summary": "中部深坑北壁隐藏精英战；熄灭十三盏矿灯打断回血，战后获得真结局铁哨 C2_08。"
      },
      {
        "encounter_id": "encounter.ch2_east_barricade",
        "name": "E2 · 东桥头灯油路障清剿",
        "site_id": "12",
        "tactical_surfaces": [
          "LampOil",
          "Fire"
        ],
        "summary": "东崖 84m 崖口防线；利用 LampOil 油桶与高差优势完成连环火海清场。"
      },
      {
        "encounter_id": "encounter.ch2_wrath_furnace_boss",
        "name": "E4 · 黑砧主高炉 · 暴怒罪子双阶段决战",
        "site_id": "17",
        "tactical_surfaces": [
          "MoltenSlag",
          "Water",
          "SteamCloud",
          "CinderAsh"
        ],
        "summary": "192m 绝壁峰顶终极 Boss 战：拉动淬火水闸降温制雾、吹响铁哨 C2_08 破除暴怒护盾。"
      }
    ],
    "monster_zones": [
      {
        "zone_id": "M1",
        "name": "南坡雪狼群",
        "count": 3,
        "bypass_hint": "沿西坡生活区主阶可避开",
        "xy": [
          136.875,
          160.0
        ],
        "polygon": [
          [
            112.5,
            170.0
          ],
          [
            152.5,
            182.5
          ],
          [
            162.5,
            147.5
          ],
          [
            120.0,
            140.0
          ]
        ]
      },
      {
        "zone_id": "M2",
        "name": "冰渡伏击组 (E1)",
        "count": 3,
        "bypass_hint": "走西北 114m 悬崖绞盘钢索可完全绕过",
        "xy": [
          489.375,
          105.0
        ],
        "polygon": [
          [
            452.5,
            127.5
          ],
          [
            517.5,
            130.0
          ],
          [
            527.5,
            82.5
          ],
          [
            460.0,
            80.0
          ]
        ]
      },
      {
        "zone_id": "M3",
        "name": "西崖潜行犬窝",
        "count": 2,
        "bypass_hint": "贴礼拜堂西岩潜行可规避",
        "xy": [
          261.875,
          417.5
        ],
        "polygon": [
          [
            232.5,
            432.5
          ],
          [
            282.5,
            440.0
          ],
          [
            292.5,
            402.5
          ],
          [
            240.0,
            395.0
          ]
        ]
      },
      {
        "zone_id": "M4",
        "name": "露天矿坑巡逻队",
        "count": 3,
        "bypass_hint": "走矿坑上层栈道可俯射或绕行",
        "xy": [
          441.875,
          218.125
        ],
        "polygon": [
          [
            407.5,
            237.5
          ],
          [
            467.5,
            245.0
          ],
          [
            477.5,
            197.5
          ],
          [
            415.0,
            192.5
          ]
        ]
      },
      {
        "zone_id": "M5",
        "name": "三号深井守矿徒",
        "count": 3,
        "bypass_hint": "守卫深井升降铁笼，可借矿车掩体逐个击破",
        "xy": [
          515.625,
          310.0
        ],
        "polygon": [
          [
            480.0,
            332.5
          ],
          [
            542.5,
            337.5
          ],
          [
            552.5,
            287.5
          ],
          [
            487.5,
            282.5
          ]
        ]
      },
      {
        "zone_id": "M6",
        "name": "冤魂冢焦炭体 (E3)",
        "count": 3,
        "bypass_hint": "可选隐藏精英战，奖励安雅铁哨 C2_08",
        "xy": [
          578.75,
          413.125
        ],
        "polygon": [
          [
            545.0,
            435.0
          ],
          [
            605.0,
            440.0
          ],
          [
            612.5,
            390.0
          ],
          [
            552.5,
            387.5
          ]
        ]
      },
      {
        "zone_id": "M7",
        "name": "东桥路障营 (E2)",
        "count": 4,
        "bypass_hint": "从悬崖索道空降可反绕路障背后",
        "xy": [
          690.0,
          285.625
        ],
        "polygon": [
          [
            655.0,
            307.5
          ],
          [
            717.5,
            312.5
          ],
          [
            725.0,
            262.5
          ],
          [
            662.5,
            260.0
          ]
        ]
      },
      {
        "zone_id": "M8",
        "name": "洗矿油槽伏兵",
        "count": 4,
        "bypass_hint": "先点燃油沟可一次性重创下层敌群",
        "xy": [
          758.75,
          166.25
        ],
        "polygon": [
          [
            722.5,
            190.0
          ],
          [
            787.5,
            195.0
          ],
          [
            795.0,
            142.5
          ],
          [
            730.0,
            137.5
          ]
        ]
      },
      {
        "zone_id": "M9",
        "name": "水轮蒸汽洼",
        "count": 2,
        "bypass_hint": "走水力锻坊二楼木廊可避开",
        "xy": [
          825.0,
          241.25
        ],
        "polygon": [
          [
            792.5,
            262.5
          ],
          [
            850.0,
            267.5
          ],
          [
            857.5,
            220.0
          ],
          [
            800.0,
            215.0
          ]
        ]
      },
      {
        "zone_id": "M10",
        "name": "熔渣盘道炉卫",
        "count": 4,
        "bypass_hint": "拉响熔渣蒸汽阀可借白雾潜行贴近",
        "xy": [
          827.5,
          396.25
        ],
        "polygon": [
          [
            792.5,
            417.5
          ],
          [
            855.0,
            422.5
          ],
          [
            862.5,
            375.0
          ],
          [
            800.0,
            370.0
          ]
        ]
      }
    ],
    "resource_zones": [
      {
        "zone_id": "R1",
        "name": "驿口补给马车",
        "item": "暖油灯芯 ×2、洁净绷带 ×2",
        "xy": [
          72.5,
          62.5
        ],
        "polygon": []
      },
      {
        "zone_id": "R2",
        "name": "旅驿地窖酒坛",
        "item": "烈性麦酒（抗寒/助燃）×2",
        "xy": [
          217.5,
          130.0
        ],
        "polygon": []
      },
      {
        "zone_id": "R3",
        "name": "礼拜堂雪莲药圃",
        "item": "寒地止血草 ×3",
        "xy": [
          112.5,
          402.5
        ],
        "polygon": []
      },
      {
        "zone_id": "R4",
        "name": "西崖弃矿工具箱",
        "item": "精钢撬棍 ×1、老矿工手记",
        "xy": [
          257.5,
          345.0
        ],
        "polygon": []
      },
      {
        "zone_id": "R5",
        "name": "绞盘塔军械箱",
        "item": "教廷黑火药包 ×1、绞盘备用栓",
        "xy": [
          322.5,
          505.0
        ],
        "polygon": []
      },
      {
        "zone_id": "R6",
        "name": "谷底沉箱打捞点",
        "item": "高纯铅锭 ×2",
        "xy": [
          512.5,
          70.0
        ],
        "polygon": []
      },
      {
        "zone_id": "R7",
        "name": "矿坑爆破火药箱",
        "item": "矿用雷管火药 ×2",
        "xy": [
          457.5,
          277.5
        ],
        "polygon": []
      },
      {
        "zone_id": "R8",
        "name": "东崖提升机补给",
        "item": "风干鹿肉口粮 ×2",
        "xy": [
          632.5,
          205.0
        ],
        "polygon": []
      },
      {
        "zone_id": "R9",
        "name": "东桥头灯油储桶",
        "item": "精炼灯油瓶 ×3",
        "xy": [
          707.5,
          325.0
        ],
        "polygon": []
      },
      {
        "zone_id": "R10",
        "name": "洗选场纯铅堆",
        "item": "精炼铅块 ×2、磨刀石 ×1",
        "xy": [
          782.5,
          132.5
        ],
        "polygon": []
      },
      {
        "zone_id": "R11",
        "name": "锻坊淬火盐池",
        "item": "干冰淬火盐 ×2",
        "xy": [
          857.5,
          277.5
        ],
        "polygon": []
      },
      {
        "zone_id": "R12",
        "name": "北崖哨钟密匣",
        "item": "旧誓灰铜铃碎片 ×1",
        "xy": [
          507.5,
          547.5
        ],
        "polygon": []
      }
    ],
    "water": [
      [
        [
          530.05,
          660.0
        ],
        [
          532.35,
          645.75
        ],
        [
          535.2,
          631.5
        ],
        [
          538.5,
          617.25
        ],
        [
          541.95,
          603.0
        ],
        [
          545.4,
          588.7
        ],
        [
          548.6,
          574.45
        ],
        [
          551.3,
          560.2
        ],
        [
          553.2,
          545.95
        ],
        [
          554.1,
          531.7
        ],
        [
          553.8,
          517.45
        ],
        [
          552.15,
          503.2
        ],
        [
          549.15,
          488.95
        ],
        [
          544.8,
          474.7
        ],
        [
          539.2,
          460.45
        ],
        [
          532.5,
          446.15
        ],
        [
          524.9,
          431.9
        ],
        [
          516.7,
          417.65
        ],
        [
          508.2,
          403.4
        ],
        [
          499.75,
          389.15
        ],
        [
          491.7,
          374.9
        ],
        [
          484.3,
          360.65
        ],
        [
          477.85,
          346.4
        ],
        [
          472.55,
          332.15
        ],
        [
          468.5,
          317.85
        ],
        [
          465.85,
          303.6
        ],
        [
          464.5,
          289.35
        ],
        [
          464.45,
          275.1
        ],
        [
          465.5,
          260.85
        ],
        [
          467.5,
          246.6
        ],
        [
          470.15,
          232.35
        ],
        [
          473.25,
          218.1
        ],
        [
          476.55,
          203.85
        ],
        [
          479.75,
          189.55
        ],
        [
          482.7,
          175.3
        ],
        [
          485.2,
          161.05
        ],
        [
          487.2,
          146.8
        ],
        [
          488.55,
          132.55
        ],
        [
          489.3,
          118.3
        ],
        [
          489.5,
          104.05
        ],
        [
          489.2,
          89.8
        ],
        [
          488.6,
          75.55
        ],
        [
          487.7,
          61.3
        ],
        [
          486.75,
          47.0
        ],
        [
          485.85,
          32.75
        ],
        [
          485.05,
          18.5
        ],
        [
          484.45,
          4.25
        ],
        [
          484.05,
          -10.0
        ]
      ]
    ],
    "dialogue": {
      "schema_version": "1.0",
      "chapter_id": "chapter2_blackanvil",
      "chapter_title": "第二章 · 黑砧矿镇与断桥冶坊（暴怒罪子）",
      "region_id": "blackanvil",
      "speakers": {
        "hero.protagonist": {
          "name": "守门人",
          "english_name": "Gatekeeper",
          "accent_color": "#d6ae60"
        },
        "ally.spirit_warden": {
          "name": "守誓之灵",
          "english_name": "OathSpirit",
          "accent_color": "#6fb3a6"
        },
        "boss.wrath_grimwald": {
          "name": "暴怒罪子 · 格伦瓦尔德",
          "english_name": "Grimwald",
          "accent_color": "#e05a3a"
        },
        "npc.inquisitor_vandeveer": {
          "name": "审计官 · 范德维尔",
          "english_name": "Vandeveer",
          "accent_color": "#9ca8c2"
        },
        "npc.innkeeper_brenna": {
          "name": "掌柜 · 布兰娜",
          "english_name": "Brenna",
          "accent_color": "#d69254"
        },
        "npc.miner_henrik": {
          "name": "老矿头 · 亨里克",
          "english_name": "Henrik",
          "accent_color": "#b08968"
        },
        "npc.clerk_corvin": {
          "name": "书吏 · 科文",
          "english_name": "Corvin",
          "accent_color": "#7b9eb8"
        },
        "npc.sister_maren": {
          "name": "守墓修女 · 玛伦",
          "english_name": "Sister Maren",
          "accent_color": "#b59ec7"
        },
        "env.narrator": {
          "name": "环境叙事",
          "english_name": "Narrator",
          "accent_color": "#8f99a3"
        }
      },
      "clue_catalog": {
        "C2_01": {
          "title": "运铅板车 · 无税铅匣拓印",
          "site_id": "02",
          "locked": true
        },
        "C2_02A": {
          "title": "检铅局公账（雪崩停产伪记）",
          "site_id": "03",
          "locked": true
        },
        "C2_02B": {
          "title": "红蜡暗账（教廷密匣三口签收单）",
          "site_id": "03",
          "locked": true
        },
        "C2_03": {
          "title": "灰烬礼拜堂 · 十三无名葬碑与铜铃",
          "site_id": "04",
          "locked": true
        },
        "C2_04": {
          "title": "断桥内侧 · 教廷黑硝火油爆破痕",
          "site_id": "06",
          "locked": true
        },
        "C2_05": {
          "title": "绞盘塔密令（严禁东岸生还者过河）",
          "site_id": "05",
          "locked": true
        },
        "C2_06": {
          "title": "水力锻坊 · 砸裂的铅匣铁模",
          "site_id": "14",
          "locked": true
        },
        "C2_07": {
          "title": "三号深井 · 外部焊死的教廷铅封铁楔",
          "site_id": "09",
          "locked": true
        },
        "C2_08": {
          "title": "安雅的焦黑铁哨（真结局关键物）",
          "site_id": "10",
          "locked": true
        },
        "C2_09": {
          "title": "范德维尔怀中 · 北境大教区封口总令",
          "site_id": "16",
          "locked": true
        }
      },
      "stats_schema": {
        "observation": {
          "label": "观察",
          "base_bonus": 3
        },
        "persuasion": {
          "label": "说服",
          "base_bonus": 2
        },
        "oath_sense": {
          "label": "誓约感应",
          "base_bonus": 3
        },
        "intimidation": {
          "label": "威吓",
          "base_bonus": 2
        }
      },
      "scenes": [
        {
          "scene_id": "ch2_01_slag_inn_arrival",
          "title": "01 · 煤灰旅驿入镇（铅匣溯源与摇铃委托）",
          "location_id": "02",
          "location_name": "02 / 18 · 扇区 I · 煤灰旅驿前庭",
          "recommended_clues": [],
          "start_node": "s1_01",
          "nodes": {
            "s1_01": {
              "speaker": "env.narrator",
              "mood": "cold",
              "text": "初雪夹着煤灰拍在旅驿厚重的橡木门上。院角那辆封存三年的运铅板车覆满冰霜，而东北铁骨岭顶端那根粗壮的赤红烟柱，正把半边暮色烤得发暗。推门进去，炭火与劣质麦酒的辛辣味扑面而来。",
              "choices": [
                {
                  "choice_id": "c_s1_1",
                  "label": "亮出旧誓灰铜铃，走向擦杯子的女掌柜布兰娜",
                  "next_node": "s1_02"
                }
              ]
            },
            "s1_02": {
              "speaker": "npc.innkeeper_brenna",
              "mood": "tense",
              "text": "（手里的抹布猛地一顿，迅速瞥向门外）嘘——把那枚铜铃塞回斗篷里！教廷的灰袍探子半个钟头前才从检铅局出来。你是从南边桦坡村来的守门人？我摇铃的时候，可没料到审计官范德维尔自己会先栽在东岸高炉里。",
              "choices": [
                {
                  "choice_id": "c_s1_cart",
                  "label": "先追问院角那辆运铅板车上的厚壁铅匣拓印（获取 C2_01）",
                  "next_node": "s1_03_cart"
                },
                {
                  "choice_id": "c_s1_obs",
                  "label": "【观察 DC 12】盯住她发抖的手指：三年前逃往桦坡村的司铎，曾在这里歇脚吧？",
                  "check": {
                    "stat": "observation",
                    "dc": 12,
                    "success_node": "s1_03_secret_ok",
                    "fail_node": "s1_03_secret_fail"
                  }
                }
              ]
            },
            "s1_03_cart": {
              "speaker": "npc.innkeeper_brenna",
              "mood": "guarded",
              "grant_clues": [
                "C2_01"
              ],
              "text": "那是三年前冬月初九夜里，检铅局强征老铁匠格伦瓦尔德赶铸的三口封缄铅匣留下的压痕。隔天大雪封山，桥塌了、三号矿井也塌了……那以后东岸高炉就没熄过一天。",
              "choices": [
                {
                  "choice_id": "c_s1_to_spirit",
                  "label": "听守誓之灵的感应并前往检铅局",
                  "next_node": "s1_04_end"
                }
              ]
            },
            "s1_03_secret_ok": {
              "speaker": "npc.innkeeper_brenna",
              "mood": "guilty",
              "grant_clues": [
                "C2_01"
              ],
              "text": "（她脸色刷白，压低嗓子）……老天爷，你眼睛真毒。三年前那晚我收了范德维尔两袋银币，给那个抱着裂开铅匣的负伤司铎换了快马。这三年每回看见东岸山顶的红烟，我就觉得那十三条人命压在我房梁上！去检铅局查科文的红蜡账，再去灰烬礼拜堂看那十三座无名坟，你就全明白了。",
              "choices": [
                {
                  "choice_id": "c_s1_ok_end",
                  "label": "收好线索 C2_01，离开旅驿直奔检铅局",
                  "next_node": "s1_04_end"
                }
              ]
            },
            "s1_03_secret_fail": {
              "speaker": "npc.innkeeper_brenna",
              "mood": "defensive",
              "grant_clues": [
                "C2_01"
              ],
              "text": "（她把酒杯重重墩在柜台上）南来北往的客商多了，谁记得三年前哪匹马停过院子！你要查铅匣，自己看院角那辆废板车，再去检铅局问书吏科文——别拿审贼的眼神盯着我。",
              "choices": [
                {
                  "choice_id": "c_s1_fail_end",
                  "label": "记下铅匣压痕（C2_01），转身前往检铅局",
                  "next_node": "s1_04_end"
                }
              ]
            },
            "s1_04_end": {
              "speaker": "ally.spirit_warden",
              "mood": "grim",
              "text": "这镇子里的谎话比煤灰还厚。先去检铅局撬开那本『雪崩停产』的假账，再去断桥和西坡墓园核对人命。",
              "scene_end": {
                "next_scene": "ch2_02_assay_office_ledgers",
                "summary": "在煤灰旅驿确认铅匣出自黑砧矿镇（C2_01），锁定检铅局与灰烬礼拜堂两条调查线。"
              }
            }
          }
        },
        {
          "scene_id": "ch2_02_assay_office_ledgers",
          "title": "02 · 领主检铅局（真伪双账与绞盘钥匙）",
          "location_id": "03",
          "location_name": "03 / 18 · 扇区 I · 检铅局称台",
          "recommended_clues": [
            "C2_01"
          ],
          "start_node": "s2_01",
          "nodes": {
            "s2_01": {
              "speaker": "npc.clerk_corvin",
              "mood": "nervous",
              "grant_clues": [
                "C2_02A"
              ],
              "text": "（炭盆里正冒着烧纸的黑烟，科文慌忙把一本蓝皮公账推到你面前）大人查账请看这本！白纸黑字写得清清楚楚：三年前冬月初九大雪崩冲断石桥、震塌三号矿井，领主大人仁慈免了半季矿税，再无他事！",
              "choices": [
                {
                  "choice_id": "c_s2_c1",
                  "label": "【需线索 C2_01】拍出铅匣拓印：「那冬月初九夜里三口无税厚壁铅匣，怎么没上蓝皮账？」",
                  "requires_clues": [
                    "C2_01"
                  ],
                  "next_node": "s2_02_cornered"
                },
                {
                  "choice_id": "c_s2_intimidate",
                  "label": "【威吓 DC 12】按住他往炭盆里塞纸的手：「范德维尔已经栽在高炉里了，你还替死人烧账？」",
                  "check": {
                    "stat": "intimidation",
                    "dc": 12,
                    "success_node": "s2_02_cornered",
                    "fail_node": "s2_02_stall"
                  }
                },
                {
                  "choice_id": "c_s2_persuade",
                  "label": "【说服 DC 11】放缓语气：「审计官回来第一个灭口的就是记账的，交出副本才能保命。」",
                  "check": {
                    "stat": "persuasion",
                    "dc": 11,
                    "success_node": "s2_02_cornered",
                    "fail_node": "s2_02_stall"
                  }
                }
              ]
            },
            "s2_02_stall": {
              "speaker": "npc.clerk_corvin",
              "mood": "sweating",
              "text": "大、大人别血口喷人！我一个算盘小吏哪知道什么红蜡密匣……不过，你要真想过冰砧河去东岸看个究竟，千万别傻乎乎走谷底薄冰渡，那儿全是疯矿工！",
              "choices": [
                {
                  "choice_id": "c_s2_force_spirit",
                  "label": "让守誓之灵熄灭炭盆，强行抽回未烧尽的暗账夹页",
                  "next_node": "s2_02_cornered"
                }
              ]
            },
            "s2_02_cornered": {
              "speaker": "npc.clerk_corvin",
              "mood": "broken",
              "grant_clues": [
                "C2_02B"
              ],
              "text": "（他扑通坐回凳子，颤抖着从秤砣底座摸出一卷红蜡暗账与一把沉重铜钥匙）拿去吧、都拿去吧！暗账上白纸黑字写着范德维尔提走三口镇匣！这把钥匙能开西北悬崖绞盘塔的刹车锁——坐钢索缆车直接能飞过峡谷，不用去冰渡送死！",
              "choices": [
                {
                  "choice_id": "c_s2_end",
                  "label": "收下红蜡暗账（C2_02B）与绞盘钥匙，前往灰烬礼拜堂与断桥",
                  "next_node": "s2_03_end"
                }
              ]
            },
            "s2_03_end": {
              "speaker": "hero.protagonist",
              "mood": "analytical",
              "text": "公账写天灾，暗账写密匣。现在去西坡灰烬礼拜堂查那十三座无名坟，再到断桥头亲眼看看石拱是怎么断的。",
              "scene_end": {
                "next_scene": "ch2_03_broken_bridge_and_graves",
                "summary": "获取真伪双账（C2_02A/B）与悬崖绞盘钥匙，解锁高空滑索过河捷径。"
              }
            }
          }
        },
        {
          "scene_id": "ch2_03_broken_bridge_and_graves",
          "title": "03 · 无名坟坡与断桥定案（三路渡河抉择）",
          "location_id": "06",
          "location_name": "04–06 / 18 · 灰烬礼拜堂 & 西崖断桥拱头",
          "recommended_clues": [
            "C2_02B"
          ],
          "start_node": "s3_01",
          "nodes": {
            "s3_01": {
              "speaker": "npc.sister_maren",
              "mood": "sorrowful",
              "grant_clues": [
                "C2_03"
              ],
              "text": "（她轻抚雪地里最小的那根无名木桩，上面系着半截铜铃）十三个人，十二个是三号矿井的好小伙，最后一个是格伦瓦尔德十五岁的闺女安雅——那晚她只带了一罐热燕麦汤下井。上头不许立碑刻名，我便把他们的名字都缝进了祭坛布里。",
              "choices": [
                {
                  "choice_id": "c_s3_bridge",
                  "label": "向修女致意，带老矿头亨里克直奔西桥头查验断拱",
                  "next_node": "s3_02_bridge"
                }
              ]
            },
            "s3_02_bridge": {
              "speaker": "npc.miner_henrik",
              "mood": "angry",
              "grant_clues": [
                "C2_04"
              ],
              "text": "（亨里克拿撬棍敲掉断拱内侧的积雪，露出一大片焦黑的火油硝痕）你瞧瞧！雪崩能从桥洞底下往上炸吗？！这是教廷军用火油罐配黑硝，从桥心硬生生炸断的！他们根本不想让东岸任何活口爬回来！",
              "choices": [
                {
                  "choice_id": "c_s3_winch",
                  "label": "【高路智取】绕西北悬崖绞盘塔（POI 05 · 114m），用钥匙重启高空钢索飞渡百米深矿坑（避开冰渡伏击）",
                  "next_node": "s3_03_winch"
                },
                {
                  "choice_id": "c_s3_ice",
                  "label": "【低谷硬闯】直下 14m 谷底薄冰沉箱渡（POI 07），正面击破冰渡伏击（触发 E1，可打捞沉箱铅锭）",
                  "next_node": "s3_03_ice"
                }
              ]
            },
            "s3_03_winch": {
              "speaker": "env.narrator",
              "mood": "tense",
              "grant_clues": [
                "C2_05"
              ],
              "text": "铁轮在风雪中发出刺耳的呻吟。你在绞盘塔铁箱里同时翻出一纸『严禁东岸生还者过河』的教廷封锁密令（C2_05）。吊篮顺着百米高空钢索滑越幽蓝冰砧峡谷，整座矿镇与燃烧高炉的裂痕一览无余。",
              "scene_end": {
                "next_scene": "ch2_04_foundry_and_shaft_truth",
                "summary": "坐实十三无名坟（C2_03）、炸桥铁证（C2_04）与封锁密令（C2_05），经高空绞盘安全空降东岸。"
              }
            },
            "s3_03_ice": {
              "speaker": "ally.spirit_warden",
              "mood": "combat",
              "text": "脚下的薄冰承不住重甲矿工的脚步——用火或重击击碎薄冰（ThinIce→Water），再以连锁闪电贯穿整片冰滩！",
              "scene_end": {
                "next_scene": "ch2_04_foundry_and_shaft_truth",
                "trigger_encounter": "encounter.ch2_ice_ford",
                "summary": "进入遭遇战 E1「薄冰沉箱渡伏击」，强渡冰砧河踏上东岸。"
              }
            }
          }
        },
        {
          "scene_id": "ch2_04_foundry_and_shaft_truth",
          "title": "04 · 水力锻坊与三号深井（灭口铁楔与焦黑铁哨）",
          "location_id": "09",
          "location_name": "09–14 / 18 · 中部三号深井、北坑冤魂冢与东崖锻坊",
          "recommended_clues": [
            "C2_04"
          ],
          "start_node": "s4_01",
          "nodes": {
            "s4_01": {
              "speaker": "env.narrator",
              "mood": "heavy",
              "grant_clues": [
                "C2_06",
                "C2_07"
              ],
              "text": "突破东岸灯油路障后，水力大锻坊里砸裂的铅匣铁模（C2_06）与三号深井通风口上从外侧焊死的教廷铅封铁楔（C2_07），将三年前那场屠杀拼得严丝合缝——不是瓦斯塌方，是活埋灭口。",
              "choices": [
                {
                  "choice_id": "c_s4_tomb",
                  "label": "循着十三盏风雪不灭的矿工铜灯，深入东谷死巷「塌方冤魂冢」（挑战精英 E3）",
                  "next_node": "s4_02_tomb"
                },
                {
                  "choice_id": "c_s4_direct",
                  "label": "证据已齐，跳过冤魂冢直接沿熔渣卸料槽杀上黑砧高炉",
                  "next_node": "s4_03_skip"
                }
              ]
            },
            "s4_02_tomb": {
              "speaker": "ally.spirit_warden",
              "mood": "solemn",
              "grant_clues": [
                "C2_08"
              ],
              "text": "（击散焦炭怨熔体后，十三盏铜灯渐次熄灭，雪灰里滚出一枚刻着花纹的焦黑铁哨）这是他女儿临终前攥在掌心的铁哨——格伦瓦尔德疯魔三年，却连自己最想听的声音都已在炉火里忘掉了。收好它（C2_08）。",
              "scene_end": {
                "next_scene": "ch2_05_furnace_square_trial",
                "trigger_encounter": "encounter.ch2_mine_wraith",
                "summary": "取得灭口铁楔（C2_07）与真结局关键道具「安雅的焦黑铁哨」（C2_08）。"
              }
            },
            "s4_03_skip": {
              "speaker": "hero.protagonist",
              "mood": "grim",
              "text": "热浪已经把头顶的雪融成了沸雨。先上高炉广场审完范德维尔，再替那十三个人结账。",
              "scene_end": {
                "next_scene": "ch2_05_furnace_square_trial",
                "summary": "携带锻坊与深井铁证（C2_06/C2_07）直抵北崖高炉前庭。"
              }
            }
          }
        },
        {
          "scene_id": "ch2_05_furnace_square_trial",
          "title": "05 · 炉前审判广场（对质元凶审计官）",
          "location_id": "16",
          "location_name": "16 / 18 · 扇区 IV · 炉前审判广场",
          "recommended_clues": [
            "C2_02B",
            "C2_04",
            "C2_07"
          ],
          "start_node": "s5_01",
          "nodes": {
            "s5_01": {
              "speaker": "npc.inquisitor_vandeveer",
              "mood": "desperate",
              "text": "（被粗铁链反吊在焦黑铁柱上的银袍审计官喘着粗气喊道）守门人！快砍断铁链！里头那个疯铁匠已经彻底被『暴怒』吞噬了！我怀里有北境大教区总堂的红蜡通行令，只要你救我出去——",
              "choices": [
                {
                  "choice_id": "c_s5_confront",
                  "label": "【需线索 C2_07】举起教廷铅封铁楔：「你焊死三号矿井通风口活埋十三人时，可没提过仁慈。」",
                  "requires_clues": [
                    "C2_07"
                  ],
                  "next_node": "s5_02_exposed"
                },
                {
                  "choice_id": "c_s5_intimidate",
                  "label": "【威吓 DC 13】把风灯逼近他沾满灯油的袍角：「交出大教区密令，否则我现在就松开炉闸。」",
                  "check": {
                    "stat": "intimidation",
                    "dc": 13,
                    "success_node": "s5_02_exposed",
                    "fail_node": "s5_02_arrogant"
                  }
                },
                {
                  "choice_id": "c_s5_listen",
                  "label": "冷眼听他辩解三年前为何下令封井炸桥",
                  "next_node": "s5_02_arrogant"
                }
              ]
            },
            "s5_02_arrogant": {
              "speaker": "npc.inquisitor_vandeveer",
              "mood": "cold",
              "grant_clues": [
                "C2_09"
              ],
              "text": "（他居然冷笑起来）没错，是我下令焊死通风井、炸断石桥的！《原典》七封已经松动，只要有一点煞气泄出去，北境十座城都得陪葬！用十三条贱命换十万人活，哪一笔账不是我算赢了？！这封总堂调令给你（C2_09）——想查主封印，你迟早得跪着求教廷开门！",
              "choices": [
                {
                  "choice_id": "c_s5_to_boss_1",
                  "label": "夺下总堂密令，推开黑砧主高炉厚重铁门",
                  "next_node": "s5_03_end"
                }
              ]
            },
            "s5_02_exposed": {
              "speaker": "npc.inquisitor_vandeveer",
              "mood": "shaken",
              "grant_clues": [
                "C2_09"
              ],
              "text": "（铁证当前，他脸上最后一丝高傲崩塌，怀里的密封铜筒滑落在地）……你连深井铁楔都挖出来了。好，密令归你（C2_09）！上面写着三口铅匣的最终去向与下一处罪子坐标……别把我交给格伦瓦尔德，他会把我活活浇进黑砧里！",
              "choices": [
                {
                  "choice_id": "c_s5_to_boss_2",
                  "label": "拾起大教区密令（C2_09），迈入熊熊燃烧的黑砧主高炉",
                  "next_node": "s5_03_end"
                }
              ]
            },
            "s5_03_end": {
              "speaker": "env.narrator",
              "mood": "climax",
              "text": "沉重的铁门轰然开启。十米高的黑石高炉吞吐着滚烫红焰，一柄烧得透亮的巨锤正重重砸落在断裂的黑砧中央——『暴怒』罪子格伦瓦尔德缓缓转过身来。",
              "scene_end": {
                "next_scene": "ch2_06_blackanvil_wrath_climax",
                "trigger_encounter": "encounter.ch2_wrath_furnace_boss",
                "summary": "获取大教区封口总令（C2_09），正式步入第二章终极 Boss 战 E4「暴怒罪子 · 格伦瓦尔德」。"
              }
            }
          }
        },
        {
          "scene_id": "ch2_06_blackanvil_wrath_climax",
          "title": "06 · 黑砧主高炉与北崖哨钟（四结局终章）",
          "location_id": "17",
          "location_name": "17–18 / 18 · 黑砧主高炉殿 & 北崖哨钟回望台",
          "recommended_clues": [
            "C2_07",
            "C2_08",
            "C2_09"
          ],
          "start_node": "s6_01",
          "nodes": {
            "s6_01": {
              "speaker": "boss.wrath_grimwald",
              "mood": "wrath",
              "text": "（淬火水闸的白雾散去，老铁匠半跪在碎裂的黑砧旁，浑身冒着赤红火星，双目死死盯着胸口脉动的暴怒罪印）又来一个替教廷擦屁股的狗？！三年前他们把十三个人闷死在黑洞里，连我闺女的一声呼救都没听见……今天谁挡我烧死范德维尔，谁就一起化进这炉铁水！",
              "choices": [
                {
                  "choice_id": "c_s6_whistle",
                  "label": "【真结局前置 · 需安雅铁哨 C2_08】吹响焦黑铁哨——清脆尖啸穿透炉火轰鸣",
                  "requires_clues": [
                    "C2_08"
                  ],
                  "next_node": "s6_02_whistle"
                },
                {
                  "choice_id": "c_s6_oath",
                  "label": "【誓约感应 DC 14】以守门人容器之身强行压制暴怒罪印，逼停炉火",
                  "check": {
                    "stat": "oath_sense",
                    "dc": 14,
                    "success_node": "s6_02_vessel",
                    "fail_node": "s6_02_clash"
                  }
                },
                {
                  "choice_id": "c_s6_direct_verdict",
                  "label": "举起淬火长刃，在炉火熄灭前直接下达最终裁决",
                  "next_node": "s6_02_clash"
                }
              ]
            },
            "s6_02_whistle": {
              "speaker": "boss.wrath_grimwald",
              "mood": "broken",
              "text": "（狂暴的巨锤在半空硬生生停住。烧红的眼眶里第一次滑下混着黑灰的泪水）……那是安雅每天傍晚叫我收工吃饭的哨声。她……她临走前没有怪爹没来得及扒开石头，对不对？守门人，替我把教廷那张血账钉在全北境脸上……剩下的，让我自己砸碎这块臭铁。",
              "choices": [
                {
                  "choice_id": "c_end_1",
                  "label": "【结局 I · 折砧安魂】助格伦瓦尔德亲手砸碎暴怒罪印，公开密令令范德维尔受矿镇公审",
                  "next_node": "end_ch2_requiem"
                },
                {
                  "choice_id": "c_end_2a",
                  "label": "【结局 II · 以身承怒】在罪印碎裂瞬间以自身契印吞下『暴怒』权柄，独扛业障",
                  "next_node": "end_ch2_bear_wrath"
                }
              ]
            },
            "s6_02_vessel": {
              "speaker": "ally.spirit_warden",
              "mood": "solemn",
              "text": "暴怒罪印已被你的旧誓契印震出裂口！此刻你有三种选择：以容器之身吞下它、放任仇恨烧尽元凶，或以寒冰封炉保住教廷通行线。",
              "choices": [
                {
                  "choice_id": "c_end_2b",
                  "label": "【结局 II · 以身承怒】强行吞噬『暴怒』罪印（解锁咒术「黑砧怒锤」，业障加深）",
                  "next_node": "end_ch2_bear_wrath"
                },
                {
                  "choice_id": "c_end_3a",
                  "label": "【结局 III · 血债炉偿】放任老铁匠先将元凶投入高炉抵命，再斩断失控罪子",
                  "next_node": "end_ch2_blood_debt"
                },
                {
                  "choice_id": "c_end_4a",
                  "label": "【结局 IV · 封炉缄口】救下范德维尔换取教廷密函与矿镇十年免税，以冰封死高炉外门",
                  "next_node": "end_ch2_seal_furnace"
                }
              ]
            },
            "s6_02_clash": {
              "speaker": "env.narrator",
              "mood": "grim",
              "text": "剧烈爆炸震塌了半面高炉烟囱，格伦瓦尔德力竭倒在滚烫矿渣间，胸口的暴怒罪印仍在疯狂跳动。你必须立刻决定如何收拾这笔三年的血账。",
              "choices": [
                {
                  "choice_id": "c_end_2c",
                  "label": "【结局 II · 以身承怒】伸手按上赤红罪印，以活体容器承接『暴怒』力量",
                  "next_node": "end_ch2_bear_wrath"
                },
                {
                  "choice_id": "c_end_3b",
                  "label": "【结局 III · 血债炉偿】斩断范德维尔的活路，以高炉烈焰清算封井血债",
                  "next_node": "end_ch2_blood_debt"
                },
                {
                  "choice_id": "c_end_4b",
                  "label": "【结局 IV · 封炉缄口】救下范德维尔换取免税与教区通行令，暂封高炉",
                  "next_node": "end_ch2_seal_furnace"
                }
              ]
            },
            "end_ch2_requiem": {
              "speaker": "env.narrator",
              "mood": "ending",
              "text": "格伦瓦尔德含泪挥出此生最后一锤——伴随震彻峡谷的清鸣，暴怒罪印与黑砧同归于尽。次日清晨你登上北崖哨钟台俯瞰全谷：高炉烟柱已化作缕缕白霜，十三座新碑在灰烬礼拜堂后坡刻上了真名，而教廷总堂的冷箭正从更北方的灰仓税驿瞄向你的背影。",
              "scene_end": {
                "ending_id": "CH2_ENDING_1_REQUIEM",
                "ending_title": "结局 I · 折砧安魂（真结局）",
                "summary": "格伦瓦尔德得以安息，矿镇重掌东岸锻坊，十三冤魂刻名立碑；你携带大教区总令（C2_09）指向第三章北境主封印阴谋。"
              }
            },
            "end_ch2_bear_wrath": {
              "speaker": "env.narrator",
              "mood": "ending",
              "text": "灼骨烈焰顺着右臂直冲心脉——你在北崖风雪中握紧焦黑铁拳，深李紫契痕旁又多了一道赤红怒纹。你成功带走了第一枚完整的七罪权柄（解锁咒术『黑砧怒锤』），但守誓之灵的声音头一次带上了寒意：『两道罪痕已经开始互相撕咬了，守门人。』",
              "scene_end": {
                "ending_id": "CH2_ENDING_2_BEAR_WRATH",
                "ending_title": "结局 II · 以身承怒（容器路线）",
                "summary": "主角以活体容器承接『暴怒』罪印，获得强力咒术与后续特殊检定，但业障异化进一步加深。"
              }
            },
            "end_ch2_blood_debt": {
              "speaker": "env.narrator",
              "mood": "ending",
              "text": "范德维尔的尖叫很快被高炉铁水吞没。随后你终结了彻底燃尽的格伦瓦尔德。西岸矿工为你端来最烈的麦酒，称你为北境唯一敢替穷人讨血账的守门人；三日后，北境大教区向全境贴出了针对你的赤蜡追杀令。",
              "scene_end": {
                "ending_id": "CH2_ENDING_3_BLOOD_DEBT",
                "ending_title": "结局 III · 血债炉偿",
                "summary": "赢得矿工与北境底层死忠支持，但与北境大教区彻底决裂进入敌对通缉状态。"
              }
            },
            "end_ch2_seal_furnace": {
              "speaker": "env.narrator",
              "mood": "ending",
              "text": "你斩断铁链救下了范德维尔，用淬火寒水将高炉外门彻底冰封。审计官兑现诺言签发了黑砧矿镇十年免税契与总堂密函。可当你站在北崖哨钟台最后回望一眼时，那层厚冰之下似乎仍传出缓慢而执拗的打铁声——咚、咚、咚。",
              "scene_end": {
                "ending_id": "CH2_ENDING_4_SEAL_FURNACE",
                "ending_title": "结局 IV · 封炉缄口",
                "summary": "获得教廷官方通行便利与短期和平，但暴怒罪印未被根除，将在终章爆发猛烈反噬。"
              }
            }
          }
        }
      ]
    }
  }
];
