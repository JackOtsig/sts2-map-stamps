namespace Sts2Loc;

/// <summary>Simplified Chinese (zhs) text for Sts2MapStamps. Keys are the exact English passed to L.T / L.F.</summary>
// Terms follow the game's own zhs text: 百科大全 (Compendium), 绘画 (map drawing), 清除, 关闭, 删除,
// 随机, 右键点击, ESC. "Stamp" is 印章 (as in 王室印章), and pasting one is 盖章 / 盖下.
internal static partial class L
{
    private static readonly Dictionary<string, string> Zhs = new()
    {
        // ---- compendium entry and map toolbar
        ["Stamps"] = "印章",
        ["Browse, rename, group and delete your map stamps"] = "浏览、重命名、分组和删除你的地图印章",
        ["Choose which stamp to paste"] = "选择要盖的印章",
        ["Paste the selected stamp -- then click anywhere on the map"] = "盖下所选印章——随后点击地图上的任意位置",

        // ---- stamp screen tabs and shared buttons
        ["New Stamp"] = "新建印章",
        ["Close"] = "关闭",
        ["Use"] = "使用",
        ["Delete"] = "删除",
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
         "Rename a stamp by typing and pressing Enter. Use the Groups tab to file stamps."] =
            "共{0}个印章。当前选用：{1}。输入新名称并按回车即可重命名印章。在“分组”标签页中整理印章。",
        ["{0} stamps. Loaded for pasting: {1}. " +
         "Rename a stamp by typing and pressing Enter. Use the Groups tab to file stamps."] =
            "共{0}个印章。当前选用：{1}。输入新名称并按回车即可重命名印章。在“分组”标签页中整理印章。",
        ["No stamps yet. Use the New Stamp tab to draw one, or draw " +
         "on the map and press Save Drawing in the stamp selector."] =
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
         "Save Stamp adds it to your library."] =
            "在框内按住鼠标左键绘画，每次拖动为一笔。点击“保存印章”将其加入你的印章库。",
        ["Save Stamp"] = "保存印章",
        ["Clear"] = "清除",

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
        ["Use Group"] = "使用分组",
        ["Delete Group"] = "删除分组",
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
        ["Choose What to Paste"] = "选择要盖的印章",
        ["Loaded: {0}. Groups are set up in the compendium, under Stamps."] =
            "当前选用：{0}。分组可在百科大全的“印章”中设置。",
        ["Loaded: {0}. Groups are set up under Mods in the pause menu."] =
            "当前选用：{0}。分组可在暂停菜单的“Mods”中设置。",
        ["You have no stamps yet. Draw on the map and press Save Drawing below, or open " +
         "Mods in the pause menu to draw one on a blank pad."] =
            "你还没有印章。在地图上绘画后点击下方的“保存绘画”，或打开暂停菜单中的“Mods”，在空白画板上画一个。",
        ["You have no stamps yet. Draw on the map and press Save Drawing below, or open " +
         "Stamps in the compendium to draw one on a blank pad."] =
            "你还没有印章。在地图上绘画后点击下方的“保存绘画”，或打开百科大全中的“印章”，在空白画板上画一个。",
        ["Groups:"] = "分组：",
        ["Save Drawing"] = "保存绘画",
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
        ["On the map"] = "地图上",
        ["Show the stamp buttons"] = "显示印章按钮",
        ["Undo"] = "撤销",
        ["Take back your last stroke or stamp."] = "撤销你最近的一笔或一个印章。",
        ["Undo instead of erase all"] = "用撤销代替全部清除",
        ["The map's erase-all button takes back your last stroke or stamp. Turn this off to get erase all back."] =
            "地图上的全部清除按钮改为撤销你最近的一笔或一个印章。关闭后恢复全部清除。",
        ["The two stamp buttons next to the map's drawing tools."] = "地图绘画工具旁的两个印章按钮。",
        ["Stamp size (%)"] = "印章大小（%）",
        ["How big stamps are pasted. 100 is the size they were drawn at."] = "盖下的印章有多大。100为绘制时的大小。",
        ["Start pasting when I pick a stamp"] = "选择印章后立即开始盖章",
        ["If off, picking a stamp only loads it, and the paste button starts pasting."] =
            "关闭后，选择印章只会选用它，点击盖章按钮才开始盖章。",
        ["Keep pasting until I stop"] = "持续盖章直到我停止",
        ["If off, the stamp is put away after one paste."] = "关闭后，盖一次就会收起印章。",
        ["Stamp cursor"] = "印章光标",
        ["The cursor turns into a stamp while you're pasting."] = "盖章时光标会变成印章。",
        ["Show the pasting hint"] = "显示盖章提示",
        ["The line at the top of the map that says what you're pasting and how to stop."] =
            "地图顶部的提示，说明正在盖哪个印章以及如何停止。",
        ["Stamp picker"] = "印章选择器",
        ["Preview size"] = "预览大小",
        ["Smaller previews fit more stamps in a row."] = "预览越小，每行显示的印章越多。",
        ["Saving a drawing"] = "保存绘画",
        ["Smoothing"] = "平滑",
        ["How many pixels a saved line may differ from what you drew. " +
         "0 is the most exact. Higher values make smaller stamps, which are lighter to send in co-op."] =
            "保存的线条与你所画的线条最多可相差多少像素。0最精确。数值越高，印章数据越小，多人游戏中传输越轻松。",
        ["Groups"] = "分组",
        ["Groups pasted in random order"] = "随机顺序盖章的分组",
        ["The other groups paste their stamps in order."] = "其他分组按顺序盖章。",
        ["You have no groups yet."] = "你还没有分组。",
        ["Draw a new stamp"] = "画一个新印章",
        ["Opens a blank pad, so you don't need a map."] = "打开空白画板，不需要地图。",
        ["My stamps"] = "我的印章",
        ["Choose which stamp to paste, and rename or delete stamps."] = "选择要盖的印章，重命名或删除印章。",
        ["My groups"] = "我的分组",
        ["Sort stamps into groups that paste as a set."] = "将印章整理成可以整套盖下的分组。",
        ["This page needs a mouse. Move the mouse, then open this menu again."] =
            "此页面需要鼠标。请移动鼠标，然后重新打开此菜单。",

        // ---- emoji
        ["Emoji"] = "表情符号",
        ["My Stamps"] = "我的印章",
        ["Search, like skull or :fire:"] = "搜索，例如“骷髅”或 :fire:",
        ["No emoji match that."] = "没有匹配的表情符号。",
        ["Emoji you paste or save show up here."] = "你盖下或保存过的表情符号会显示在这里。",
        ["1 emoji"] = "1个表情符号",
        ["{0} emoji"] = "{0}个表情符号",
        ["Recent"] = "最近",
        ["People"] = "人物",
        ["Nature"] = "自然",
        ["Food"] = "食物",
        ["Activities"] = "活动",
        ["Travel"] = "旅行",
        ["Objects"] = "物品",
        ["Symbols"] = "符号",
        ["Flags"] = "旗帜",
        ["Emoji shapes traced from Twemoji (© Twitter, Inc and other contributors, CC-BY 4.0), " +
         "redrawn as single-colour lines."] =
            "表情符号的形状描自Twemoji（© Twitter, Inc及其他贡献者，CC-BY 4.0），并重绘为单色线条。",
        ["Saved {0} to your stamps."] = "已将{0}保存到你的印章。",
        ["Click to paste. Right-click to save it to your stamps."] = "点击即可盖章。右键点击可保存到你的印章。",
        ["Click an emoji to save it to your stamps. Then you can put it in groups."] =
            "点击表情符号即可保存到你的印章，之后可以放入分组。",
        ["Emoji size"] = "表情符号大小",
        ["How wide emoji are, in the map's pixels. Stamp size (%) applies on top when you paste."] =
            "表情符号的宽度（以地图像素计）。盖章时还会再乘以“印章大小（%）”。",
        ["Emoji detail"] = "表情符号细节",
        ["Less detail sends less to the other players in co-op. Saved emoji keep the detail they were saved with."] =
            "细节越少，多人游戏中发送给其他玩家的数据越少。已保存的表情符号保持保存时的细节。",
        ["Low"] = "低",
        ["Normal"] = "普通",
        ["High"] = "高",
        ["Every Discord emoji. Save the ones you like to your stamps."] = "所有Discord表情符号。把喜欢的保存到你的印章。",
        ["Copy the stamps folder's path"] = "复制印章文件夹的路径",
        ["Paste it into File Explorer's address bar to find your stamps and backups."] =
            "将其粘贴到文件资源管理器的地址栏，即可找到你的印章和备份。",
        ["Copied: {0}"] = "已复制：{0}",
    };
}
