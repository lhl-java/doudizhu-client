# 道友请出牌 · 全 5 端 Unity 6 客户端 (`lhl-java/doudizhu-client`)

面向 **PC + Android + iOS + WebGL + 微信小游戏** 的多人联机斗地主客户端（Unity `6000.6.0f1`）。

## 关键设计

- **跨 5 端统一传输层（`Assets/Scripts/Net/`）**：
  - WebGL / 微信小游戏：`Assets/Plugins/WebGL/DdzWebSocket.jslib` 自动识别微信小游戏 `wx.connectSocket` 与标准浏览器 `WebSocket`，传输二进制 Muduo Protobuf 帧。
  - PC / Android / iOS：支持原生 TCP (`TcpFramedTransport`) 与原生 `ClientWebSocket` (`WebSocketFramedTransport`) 双栈，协议帧字节级一致。
- **美术按需导出与小游戏包体控制**：
  - 不直接将 584 MB 的 `../art` 源仓挂载到 `Assets/`；在父仓运行 `.\scripts\sync-art.ps1` 按 `art/assets/game/loading-plan.json` 只导出生产图集与必需独立纹理到 `Assets/StreamingAssets/DdzArt/`（微信小游戏发布时上传 CDN 远程加载）。
- **协议生成**：
  - 在父仓运行 `.\scripts\sync-proto.ps1` 自动将 `../server-ddz/proto/doudizhu/doudizhu.proto` 生成到 `Assets/Scripts/Proto/Generated/Doudizhu/Doudizhu.cs`。
