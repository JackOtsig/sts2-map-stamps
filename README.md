# Map Stamps

A mod for Slay the Spire 2. [Get it on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3816214460).

The map already lets you draw on it. Map Stamps lets you save a drawing and use it again.

Save any drawing as a stamp and paste it as many times as you like. The map's drawing toolbar gets two new buttons: a **selector** for picking which stamp to paste, and a **paster** that drops it wherever you click. While a stamp is armed the cursor turns into it, so you can always tell which mode you're in.

The map's erase-all button becomes an **undo** button. It takes back your last stroke, or the whole stamp you just pasted. If you'd rather have erase all, there's a setting for it in SSMM (see below).

**Emoji:** every emoji in Discord, about 1,900 of them, is in the picker's Emoji tab, in Discord's categories. Search by Discord name, like :fire: or :thumbsup:. Click one to paste it, or right-click to save it to your stamps so you can put it in groups. Map drawings are one colour, so emoji are drawn as outlines in your character's colour, with dark parts like eyes and mouths shaded in. Skin tones would all look the same, so there's one of each.

Your stamps are managed on four pages. If you have SSMM (Slay the Spire Mod Menu) 0.2.0 or newer, they're in its Control Panel, along with the mod's settings. Otherwise they're under Stamps in the Compendium. You don't need SSMM to use this mod.

- **New Stamp** opens a blank pad, so you can draw a stamp without a map.
- **Stamps** is your library, where you rename, review and delete them.
- **Groups** lets you sort stamps into groups and paste a whole group as a set, either in order or at random.
- **Emoji** lists every Discord emoji, to save to your stamps.

Mark your elite routes, flag the shops, or draw a skull on whatever killed you last time.

Stamps are saved in the game's data folder, outside the mod, so updating or even uninstalling the mod won't delete them. On Windows the file is `%AppData%\SlayTheSpire2\Sts2MapStamps\stamps.json`. Copy it somewhere to back up your library, or to take it to another PC.

Map Stamps doesn't change gameplay at all, so it won't stop you joining a co-op lobby. Only you need it: the other players don't, and they see your stamps as ordinary map drawings.

Emoji shapes traced from [Twemoji](https://github.com/jdecked/twemoji) (© Twitter, Inc and other contributors, [CC-BY 4.0](https://creativecommons.org/licenses/by/4.0/)), redrawn as single-colour lines.

![](docs/image.png)

![](docs/01-save.png)

![](docs/02-picker.png)

![](docs/03-emoji.png)

![](docs/04-pad.png)

![](docs/05-library.png)

![](docs/06-groups.png)

![](docs/07-undo.png)

![](docs/08-partner.png)

![](docs/09-settings.png)

## Building

You need the .NET 9 SDK. Run `dotnet build -c Release`. It uses your installed copy of the game if it finds one, and public reference assemblies if it doesn't. The mod is `bin/Release/net9.0/Sts2MapStamps.dll` plus `Sts2MapStamps.json`.

Built for game version 0.111.1. Some code comments mention `docs/`, `research/` and `tools/` files from my own workspace. They aren't in this repo and you don't need them to build.

## License

The code in this repo is under the [MIT license](LICENSE). Some data in it is not: see [THIRD-PARTY.md](THIRD-PARTY.md) (for Map Stamps, the emoji shapes in Emoji/emoji.tsv are CC-BY 4.0). This is an unofficial fan mod. Slay the Spire 2 belongs to Mega Crit, and none of the game's files are included.

## 简体中文

地图本来就可以绘画。本模组可以把你在地图上的绘画保存为印章，之后反复粘贴。

地图绘画工具栏会新增两个按钮：一个用来选择要粘贴的印章，一个用来把印章粘贴到你点击的位置。如果装有SSMM（Slay the Spire Mod Menu）0.2.0或更新版本，印章在SSMM的Control Panel中管理，那里还有本模组的设置；否则在百科大全中新增的“印章”页面里管理。本模组不需要SSMM也能使用。可以直接画新的印章，可以重命名、删除，也可以分组后按顺序或随机整组粘贴。

地图上的“全部清除”按钮变为撤销按钮：撤销你最近的一笔，或刚盖下的整个印章。可以在SSMM中恢复为全部清除。

印章选择器的“表情符号”标签页中有Discord的全部表情符号（约1,900个），按Discord的分类排列，可以用Discord名称（例如 :fire:）或中文名称搜索。点击即可盖章，右键点击可保存到你的印章。地图绘画只有一种颜色，所以表情符号会以你角色颜色的线条画出，眼睛、嘴巴等深色部分用斜线填充。表情符号形状描自Twemoji（© Twitter, Inc及其他贡献者，CC-BY 4.0），并重绘为单色线条。

印章保存在游戏数据文件夹中（Windows：%AppData%\SlayTheSpire2\Sts2MapStamps\stamps.json），更新或卸载模组都不会丢失。本模组不影响游戏玩法，不会妨碍你加入多人游戏。只有你需要安装：其他玩家不需要，他们会把你的印章看作普通的地图绘画。

本模组的界面文字支持简体中文和繁體中文，跟随游戏的语言设置。
