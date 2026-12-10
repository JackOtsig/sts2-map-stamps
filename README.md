# Map Stamps

A mod for Slay the Spire 2. [Get it on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3816214460).

The map already lets you draw on it. Map Stamps lets you save a drawing and use it again.

Save any drawing as a stamp and paste it as many times as you like. The map's drawing toolbar gets two new buttons: a **selector** for picking which stamp to paste, and a **paster** that drops it wherever you click. While a stamp is armed the cursor turns into it, so you can always tell which mode you're in.

Your stamps are managed on three pages. If you have SSMM (Slay the Spire Mod Menu) 0.2.0 or newer, they're in its Control Panel, along with the mod's settings. Otherwise they're under Stamps in the Compendium. You don't need SSMM to use this mod.

- **New Stamp** opens a blank pad, so you can draw a stamp without a map.
- **Stamps** is your library, where you rename, review and delete them.
- **Groups** lets you sort stamps into groups and paste a whole group as a set, either in order or at random.

Mark your elite routes, flag the shops, or draw a skull on whatever killed you last time.

Stamps are saved in the game's data folder, outside the mod, so updating or even uninstalling the mod won't delete them. On Windows the file is `%AppData%\SlayTheSpire2\Sts2MapStamps\stamps.json`. Copy it somewhere to back up your library, or to take it to another PC.

Map Stamps doesn't change gameplay at all, so it won't stop you joining a co-op lobby. Only you need it: the other players don't, and they see your stamps as ordinary map drawings.

![](docs/image.png)

![](docs/01-ssmm-stamps-screen-stamps.png)

![](docs/02-ssmm-stamps-screen-newstamp.png)

![](docs/03-ssmm-stamps-screen-groups.png)

![](docs/04-ssmm-stamps-picker.png)

![](docs/05-ssmm-ssmm-sts2mapstamps.png)

## Building

You need the .NET 9 SDK. Run `dotnet build -c Release`. It uses your installed copy of the game if it finds one, and public reference assemblies if it doesn't. The mod is `bin/Release/net9.0/Sts2MapStamps.dll` plus `Sts2MapStamps.json`.

Built for game version 0.111.1. Some code comments mention `docs/`, `research/` and `tools/` files from my own workspace. They aren't in this repo and you don't need them to build.

## License

The code in this repo is under the [MIT license](LICENSE). This is an unofficial fan mod. Slay the Spire 2 belongs to Mega Crit, and none of the game's files are included.

## 简体中文

地图本来就可以绘画。本模组可以把你在地图上的绘画保存为印章，之后反复粘贴。

地图绘画工具栏会新增两个按钮：一个用来选择要粘贴的印章，一个用来把印章粘贴到你点击的位置。如果装有SSMM（Slay the Spire Mod Menu）0.2.0或更新版本，印章在SSMM的Control Panel中管理，那里还有本模组的设置；否则在百科大全中新增的“印章”页面里管理。本模组不需要SSMM也能使用。可以直接画新的印章，可以重命名、删除，也可以分组后按顺序或随机整组粘贴。

印章保存在游戏数据文件夹中（Windows：%AppData%\SlayTheSpire2\Sts2MapStamps\stamps.json），更新或卸载模组都不会丢失。本模组不影响游戏玩法，不会妨碍你加入多人游戏。只有你需要安装：其他玩家不需要，他们会把你的印章看作普通的地图绘画。

本模组的界面文字支持简体中文和繁體中文，跟随游戏的语言设置。
