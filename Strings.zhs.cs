namespace Sts2Loc;

/// <summary>Simplified Chinese (zhs) text for Sts2MapStamps. Keys are the exact English passed to L.T / L.F.</summary>
// Terms follow the game's own zhs text: 百科大全 (Compendium), 绘画 (map drawing), 清除, 关闭, 删除,
// 随机, 右键点击, ESC. "Stamp" is 印章 (as in 王室印章), and pasting one is 盖章 / 盖下.
internal static partial class L
{
    private static readonly Dictionary<string, string> Zhs = new()
    {
        // ---- compendium entry and map toolbar
        ["STAMPS"] = "印章",
        ["Browse, rename, group and delete your map stamps"] = "浏览、重命名、分组和删除你的地图印章",
        ["Choose which stamp to paste"] = "选择要盖的印章",
        ["Paste the selected stamp -- then click anywhere on the map"] = "盖下所选印章——随后点击地图上的任意位置",

        // ---- stamp screen tabs and shared buttons
        ["NEW STAMP"] = "新建印章",
        ["GROUPS"] = "分组",
        ["CLOSE"] = "关闭",
        ["USE"] = "使用",
        ["DELETE"] = "删除",
        ["Loaded"] = "已选用",
        ["name"] = "名称",

        // ---- default names and paste-target captions
        ["Stamp {0}"] = "印章{0}",
        ["Group {0}"] = "分组{0}",
        ["Ungrouped"] = "未分组",
        ["nothing"] = "无",
        ["{0} ({1} stamp, random)"] = "{0}（{1}个印章，随机）",
        ["{0} ({1} stamps, random)"] = "{0}（{1}个印章，随机）",
        ["{0} ({1} stamp, in order)"] = "{0}（{1}个印章，按顺序）",
        ["{0} ({1} stamps, in order)"] = "{0}（{1}个印章，按顺序）",

        // ---- STAMPS tab
        ["{0} stamp. Loaded for pasting: {1}. " +
         "Rename a stamp by typing and pressing Enter. Use the GROUPS tab to file stamps."] =
            "共{0}个印章。当前选用：{1}。输入新名称并按回车即可重命名印章。在“分组”标签页中整理印章。",
        ["{0} stamps. Loaded for pasting: {1}. " +
         "Rename a stamp by typing and pressing Enter. Use the GROUPS tab to file stamps."] =
            "共{0}个印章。当前选用：{1}。输入新名称并按回车即可重命名印章。在“分组”标签页中整理印章。",
        ["No stamps yet. Use the NEW STAMP tab to draw one, or draw " +
         "on the map and press SAVE DRAWING in the stamp selector."] =
            "还没有印章。可以在“新建印章”标签页中画一个，或在地图上绘画后，在印章选择器中点击“保存绘画”。",
        ["Groups: {0}"] = "分组：{0}",
        [", "] = "、",
        ["{0} stroke"] = "{0}笔",
        ["{0} strokes"] = "{0}笔",
        ["{0} point"] = "{0}个点",
        ["{0} points"] = "{0}个点",
        ["{0}   |   {1}, {2}"] = "{0}   |   {1}，{2}",
        ["{0} ({1} stroke)"] = "{0}（{1}笔）",
        ["{0} ({1} strokes)"] = "{0}（{1}笔）",

        // ---- NEW STAMP tab (drawing pad)
        ["Hold the left mouse button inside the box to draw. Each drag is one stroke. " +
         "SAVE STAMP adds it to your library."] =
            "在框内按住鼠标左键绘画，每次拖动为一笔。点击“保存印章”将其加入你的印章库。",
        ["SAVE STAMP"] = "保存印章",
        ["CLEAR"] = "清除",

        // ---- GROUPS tab
        ["No groups yet. Press + above to make one, then click stamps below to add them. " +
         "A group can be pasted as a set: in order, or at random."] =
            "还没有分组。点击上方的“+”新建一个分组，再点击下方的印章将其加入。分组可以作为一整套来盖章：按顺序或随机。",
        ["Create a new group"] = "新建分组",
        ["{0} - {1} stamp, random order"] = "{0}：{1}个印章，随机顺序",
        ["{0} - {1} stamps, random order"] = "{0}：{1}个印章，随机顺序",
        ["{0} - {1} stamp, in order"] = "{0}：{1}个印章，按顺序",
        ["{0} - {1} stamps, in order"] = "{0}：{1}个印章，按顺序",
        ["group name"] = "分组名称",
        ["USE GROUP"] = "使用分组",
        ["DELETE GROUP"] = "删除分组",
        ["Randomize order"] = "随机顺序",
        ["On: each paste puts down a random stamp from this group. " +
         "Off: pastes cycle through the group in order, then loop back to the first."] =
            "开启：每次盖章随机盖下此分组中的一个印章。关闭：按顺序轮流盖下分组中的印章，全部盖完后回到第一个。",
        ["Randomize is OFF: pastes cycle through \"{0}\" in order -- 1st paste the " +
         "first stamp, 2nd the second, and so on through all {1}, then back to the first."] =
            "随机顺序已关闭：按顺序轮流盖下“{0}”中的印章——第1次盖第一个，第2次盖第二个，依此类推直到全部{1}个，然后回到第一个。",
        ["Randomize is ON: every paste puts down a random one of the {0} stamp in \"{1}\"."] =
            "随机顺序已开启：每次盖章都会从“{1}”的{0}个印章中随机盖下一个。",
        ["Randomize is ON: every paste puts down a random one of the {0} stamps in \"{1}\"."] =
            "随机顺序已开启：每次盖章都会从“{1}”的{0}个印章中随机盖下一个。",
        ["Click a stamp to add or remove it from \"{0}\". {1} of {2} selected."] =
            "点击印章，将其加入“{0}”或从中移除。已选中{1}个，共{2}个。",

        // ---- map: stamp selector and paste mode
        ["CHOOSE WHAT TO PASTE"] = "选择要盖的印章",
        ["Loaded: {0}. Groups are set up in the compendium, under Stamps."] =
            "当前选用：{0}。分组可在百科大全的“印章”中设置。",
        ["You have no stamps yet. Draw on the map and press SAVE DRAWING below, or open " +
         "Stamps in the compendium to draw one on a blank pad."] =
            "你还没有印章。在地图上绘画后点击下方的“保存绘画”，或打开百科大全中的“印章”，在空白画板上画一个。",
        ["Groups:"] = "分组：",
        ["SAVE DRAWING"] = "保存绘画",
        ["Pasting {0}  --  click the map to place it, right-click or Escape to stop."] =
            "正在盖章：{0}——点击地图盖下，右键点击或按ESC停止。",

        // SSMM: settings and Control Panel
        ["Back up my stamps"] =
            "备份我的印章",
        ["Saves a copy of all your stamps and groups in the stamps folder."] =
            "将所有印章和分组的副本保存到印章文件夹。",
        ["You have no stamps yet."] =
            "你还没有印章。",
        ["Saved as {0}."] =
            "已保存为{0}。",
        ["Open the stamps folder"] =
            "打开印章文件夹",
    };
}
