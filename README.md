# 道友请出牌 · 全 5 端 Unity 6 客户端 (`lhl-java/doudizhu-client`)

面向 **PC + Android + iOS + WebGL + 微信小游戏** 的多人联机斗地主客户端（Unity `6000.6.0f1`）。

## 已实现功能

- **入口场景**：`Assets/Scenes/DoudizhuOnlineMain.unity`（由 `Doudizhu/Create or Open Online Game Scene` 生成并自动注册构建列表）。
- **跨 5 端统一传输层（`Assets/Scripts/Net/`）**：
  - WebGL / 微信小游戏：`Assets/Plugins/WebGL/DdzWebSocket.jslib` 自动适配 `wx.connectSocket` 与标准浏览器 `WebSocket`，承载二进制 Muduo Protobuf 帧。
  - PC / Android / iOS：支持 `WebSocketFramedTransport`（统一 WSS 通道）与 `TcpFramedTransport`（原生 TCP）双栈。
- **道家 Q 版实装美术与动效（`Assets/Scripts/Art/`）**：
  - `DdzArtLoader` 解析 `StreamingAssets/DdzArt/assets/game/atlas.json`（194 切片含 54 张牌、选中光框、地主/农民徽章、UI 控件与 12 组 FX）与 `runtime-index.json`（日夜庭院、玉绿/桃花牌桌、3 位角色 + 6 套道童服装独立胜负姿势），支持微信小游戏设置 `remoteBaseUrl` 走 CDN 远程加载。
  - `DdzActorRig` 实现脚底锚点 `[512,920]` 的 15 组角色关键帧动作与 8 种表情气泡；`DdzFxPlayer` 实现 12 组牌局特效时序播放。
- **完整多人牌局交互（`Assets/Scripts/Gameplay/` & `UI/`）**：
  - 经典场/排位场 3 人联机匹配、6 位房号好友房创建/加入、角色换装衣橱、日夜庭院/牌桌实时切换。
  - 滑选/点选手牌（`DdzCardView`）、客户端实时牌型校验与「提示」循环出牌（`DdzCardRules`）、实时「记牌器」、叫分/加倍/托管/快捷道友聊天/断线重连恢复私密手牌与终局结算弹窗。
- **5 端构建菜单（`Assets/Editor/DdzPlatformBuildTools.cs`）**：
  - `Doudizhu/Build/Windows PC (x64)`、`Android APK`、`iOS Xcode Project`、`WebGL & WeChat Mini-Game Base`。
