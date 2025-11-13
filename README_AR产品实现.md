# AR眼镜虚拟玩偶社交产品 - 实现指南

## 快速开始

### 1. 环境准备

#### Unity开发环境
- Unity 2021.3 LTS 或更高版本
- AR Foundation 4.2+
- ARCore (Android) 或 ARKit (iOS)

#### 安装步骤
```bash
# 1. 安装Unity Hub和Unity编辑器
# 下载地址: https://unity.com/download

# 2. 创建新项目
# 选择3D模板，确保包含AR Foundation包

# 3. 安装必要的包（通过Package Manager）
# - AR Foundation
# - ARCore XR Plugin (Android)
# - ARKit XR Plugin (iOS)
# - XR Interaction Toolkit
```

### 2. 项目结构

```
ARAvatarProject/
├── Assets/
│   ├── Scripts/
│   │   ├── ARAvatarController.cs      # 主控制器
│   │   ├── BodyTrackingController.cs  # 身体追踪
│   │   ├── SocialNetworkManager.cs    # 社交网络
│   │   └── FacialExpressionController.cs
│   ├── Prefabs/
│   │   └── Avatars/                   # 虚拟形象预制体
│   ├── Models/                         # 3D模型资源
│   ├── Materials/                      # 材质和贴图
│   └── Scenes/
│       └── MainScene.unity            # 主场景
├── Packages/
└── ProjectSettings/
```

### 3. 基础场景设置

#### 步骤1：创建AR场景
1. 创建新场景
2. 删除默认Main Camera
3. 添加AR Session和AR Session Origin
4. 添加AR Camera Manager到AR Session Origin

#### 步骤2：设置虚拟形象
1. 导入3D模型（FBX格式）
2. 创建Avatar预制体
3. 添加Animator组件
4. 配置Avatar骨骼映射

#### 步骤3：添加脚本
1. 将`ARAvatarController.cs`添加到场景中的空GameObject
2. 将`BodyTrackingController.cs`添加到Avatar预制体
3. 将`SocialNetworkManager.cs`添加到场景管理器

### 4. 代码使用示例

#### 基础AR虚拟形象显示
```csharp
// 在Unity Inspector中设置
// 1. 将ARAvatarController脚本添加到GameObject
// 2. 拖拽AR Camera Manager到arCameraManager字段
// 3. 拖拽AR Session Origin到sessionOrigin字段
// 4. 拖拽Avatar预制体到avatarPrefab字段
```

#### 更换虚拟形象
```csharp
ARAvatarController controller = FindObject<ARAvatarController>();
GameObject newAvatar = Resources.Load<GameObject>("Avatars/new_avatar");
controller.ChangeAvatar(newAvatar);
```

#### 加入社交房间
```csharp
SocialNetworkManager socialManager = FindObject<SocialNetworkManager>();
socialManager.JoinRoom("room_001");
```

## 技术集成指南

### MediaPipe身体追踪集成

#### 1. 安装MediaPipe Unity插件
```bash
# 使用Git子模块或直接下载
git submodule add https://github.com/homuler/MediaPipeUnityPlugin.git
```

#### 2. 在BodyTrackingController中集成
```csharp
// 替换GetBodyKeyPoints()方法
Vector3[] GetBodyKeyPoints()
{
    // 使用MediaPipe获取姿态关键点
    var landmarks = MediaPipeProcessor.GetPoseLandmarks();
    return ConvertToVector3Array(landmarks);
}
```

### WebSocket服务器设置

#### Node.js服务器示例
```javascript
// server.js
const WebSocket = require('ws');
const wss = new WebSocket.Server({ port: 8080 });

const rooms = new Map();

wss.on('connection', (ws) => {
  ws.on('message', (message) => {
    const data = JSON.parse(message);
    
    switch(data.type) {
      case 'join_room':
        handleJoinRoom(ws, data);
        break;
      case 'sync_state':
        broadcastToRoom(data.roomId, message, ws);
        break;
    }
  });
});

function handleJoinRoom(ws, data) {
  // 房间管理逻辑
  if (!rooms.has(data.roomId)) {
    rooms.set(data.roomId, new Set());
  }
  rooms.get(data.roomId).add(ws);
  
  // 通知其他用户
  broadcastToRoom(data.roomId, JSON.stringify({
    type: 'user_joined',
    userId: data.userId
  }), ws);
}
```

## 硬件测试

### 推荐的AR眼镜开发套件

1. **Nreal Light/Air**
   - 价格：$379-$599
   - 支持：Unity AR Foundation
   - 重量：~85g

2. **Rokid Air**
   - 价格：$299
   - 支持：Android/iOS
   - 重量：~83g

3. **Magic Leap 2**（企业级）
   - 价格：$3299
   - 支持：完整的AR SDK
   - 重量：~260g

### 测试清单

- [ ] AR追踪稳定性测试
- [ ] 延迟测试（目标<20ms）
- [ ] 电池续航测试
- [ ] 发热测试
- [ ] 显示清晰度测试
- [ ] 多人同步测试

## 性能优化

### 1. 渲染优化
- 使用LOD（细节层次）系统
- 遮挡剔除
- 批处理渲染
- 降低阴影质量

### 2. 网络优化
- 只同步附近用户（距离阈值）
- 降低同步频率（根据距离）
- 使用UDP协议
- 客户端预测

### 3. 电池优化
- 动态分辨率调整
- 降低帧率（60fps足够）
- 关闭不必要的传感器
- 智能休眠模式

## 常见问题

### Q: AR追踪不稳定怎么办？
A: 
1. 确保环境光线充足
2. 检查摄像头权限
3. 增加特征点检测
4. 使用IMU辅助追踪

### Q: 虚拟形象与真实环境不匹配？
A:
1. 实现遮挡检测
2. 光照估计和匹配
3. 阴影投射到真实表面

### Q: 多人同步延迟高？
A:
1. 使用区域同步（只同步附近用户）
2. 客户端预测
3. 状态插值
4. 选择低延迟服务器

## 下一步开发

1. **完善身体追踪**
   - 集成MediaPipe或OpenPose
   - 实现手部追踪
   - 添加面部表情捕捉

2. **社交功能扩展**
   - 好友系统
   - 语音聊天
   - 虚拟空间编辑器
   - 活动系统

3. **内容生态**
   - 虚拟形象商店
   - 服装和配饰系统
   - 用户生成内容（UGC）

4. **硬件定制**
   - 与硬件厂商合作
   - 定制化设计
   - 量产准备

## 参考资源

- [Unity AR Foundation文档](https://docs.unity3d.com/Packages/com.unity.xr.arfoundation@4.2/manual/index.html)
- [MediaPipe Unity插件](https://github.com/homuler/MediaPipeUnityPlugin)
- [WebRTC文档](https://webrtc.org/)
- [ARCore开发者指南](https://developers.google.com/ar)

## 许可证

本项目代码仅供学习和参考使用。

