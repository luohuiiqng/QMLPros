using UnityEngine;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using Newtonsoft.Json;

/// <summary>
/// 社交网络管理器
/// 处理多人同步、好友系统、语音通信等社交功能
/// </summary>
public class SocialNetworkManager : MonoBehaviour
{
    [Header("网络设置")]
    public string serverURL = "ws://your-server.com:8080";
    public int maxUsersPerRoom = 50;
    
    [Header("同步设置")]
    public float syncInterval = 0.1f; // 同步间隔（秒）
    public float nearbyDistance = 10f; // 附近用户距离阈值
    
    private WebSocketClient wsClient;
    private Dictionary<string, RemoteUser> remoteUsers = new Dictionary<string, RemoteUser>();
    private string currentUserId;
    private string currentRoomId;
    
    // 用户数据结构
    [System.Serializable]
    public class UserData
    {
        public string userId;
        public string username;
        public Vector3 position;
        public Quaternion rotation;
        public string avatarId;
        public Dictionary<string, float> animationParams;
    }
    
    // 远程用户类
    public class RemoteUser
    {
        public string userId;
        public GameObject avatarInstance;
        public UserData lastData;
        public float lastUpdateTime;
    }
    
    void Start()
    {
        // 初始化WebSocket连接
        InitializeNetwork();
        
        // 加载当前用户信息
        LoadCurrentUser();
    }
    
    void Update()
    {
        // 定期同步用户状态
        if (Time.time % syncInterval < Time.deltaTime)
        {
            SyncUserState();
        }
        
        // 更新远程用户位置
        UpdateRemoteUsers();
    }
    
    /// <summary>
    /// 初始化网络连接
    /// </summary>
    void InitializeNetwork()
    {
        wsClient = new WebSocketClient(serverURL);
        wsClient.OnMessage += OnNetworkMessage;
        wsClient.OnConnect += OnConnected;
        wsClient.OnDisconnect += OnDisconnected;
        
        wsClient.Connect();
    }
    
    /// <summary>
    /// 加载当前用户信息
    /// </summary>
    void LoadCurrentUser()
    {
        // 从本地存储或服务器加载用户信息
        currentUserId = SystemInfo.deviceUniqueIdentifier; // 临时使用设备ID
        // TODO: 从用户账户系统获取真实用户ID
    }
    
    /// <summary>
    /// 连接到房间
    /// </summary>
    public void JoinRoom(string roomId)
    {
        currentRoomId = roomId;
        
        var message = new
        {
            type = "join_room",
            userId = currentUserId,
            roomId = roomId
        };
        
        wsClient.Send(JsonConvert.SerializeObject(message));
    }
    
    /// <summary>
    /// 同步用户状态到服务器
    /// </summary>
    void SyncUserState()
    {
        if (wsClient == null || !wsClient.IsConnected) return;
        
        // 获取当前用户的位置和状态
        ARAvatarController avatarController = FindObjectOfType<ARAvatarController>();
        if (avatarController == null) return;
        
        Transform avatarTransform = avatarController.transform;
        
        UserData userData = new UserData
        {
            userId = currentUserId,
            username = GetCurrentUsername(),
            position = avatarTransform.position,
            rotation = avatarTransform.rotation,
            avatarId = GetCurrentAvatarId(),
            animationParams = GetAnimationParameters()
        };
        
        var message = new
        {
            type = "sync_state",
            roomId = currentRoomId,
            data = userData
        };
        
        wsClient.Send(JsonConvert.SerializeObject(message));
    }
    
    /// <summary>
    /// 处理网络消息
    /// </summary>
    void OnNetworkMessage(string message)
    {
        try
        {
            var data = JsonConvert.DeserializeObject<Dictionary<string, object>>(message);
            string type = data["type"].ToString();
            
            switch (type)
            {
                case "user_joined":
                    OnUserJoined(data);
                    break;
                    
                case "user_left":
                    OnUserLeft(data);
                    break;
                    
                case "state_update":
                    OnStateUpdate(data);
                    break;
                    
                case "room_users":
                    OnRoomUsersReceived(data);
                    break;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"处理网络消息错误: {e.Message}");
        }
    }
    
    /// <summary>
    /// 用户加入房间
    /// </summary>
    void OnUserJoined(Dictionary<string, object> data)
    {
        string userId = data["userId"].ToString();
        Debug.Log($"用户加入: {userId}");
        
        // 创建远程用户实例
        CreateRemoteUser(userId, data);
    }
    
    /// <summary>
    /// 用户离开房间
    /// </summary>
    void OnUserLeft(Dictionary<string, object> data)
    {
        string userId = data["userId"].ToString();
        
        if (remoteUsers.ContainsKey(userId))
        {
            Destroy(remoteUsers[userId].avatarInstance);
            remoteUsers.Remove(userId);
        }
    }
    
    /// <summary>
    /// 状态更新
    /// </summary>
    void OnStateUpdate(Dictionary<string, object> data)
    {
        string userId = data["userId"].ToString();
        
        if (remoteUsers.ContainsKey(userId))
        {
            var userData = JsonConvert.DeserializeObject<UserData>(data["data"].ToString());
            remoteUsers[userId].lastData = userData;
            remoteUsers[userId].lastUpdateTime = Time.time;
        }
    }
    
    /// <summary>
    /// 创建远程用户实例
    /// </summary>
    void CreateRemoteUser(string userId, Dictionary<string, object> data)
    {
        // 加载用户的虚拟形象
        string avatarId = data.ContainsKey("avatarId") ? data["avatarId"].ToString() : "default";
        GameObject avatarPrefab = LoadAvatarPrefab(avatarId);
        
        if (avatarPrefab == null)
        {
            Debug.LogWarning($"无法加载头像: {avatarId}");
            return;
        }
        
        // 实例化虚拟形象
        GameObject avatarInstance = Instantiate(avatarPrefab);
        
        RemoteUser remoteUser = new RemoteUser
        {
            userId = userId,
            avatarInstance = avatarInstance,
            lastUpdateTime = Time.time
        };
        
        remoteUsers[userId] = remoteUser;
    }
    
    /// <summary>
    /// 更新远程用户位置
    /// </summary>
    void UpdateRemoteUsers()
    {
        foreach (var kvp in remoteUsers)
        {
            RemoteUser user = kvp.Value;
            
            if (user.lastData == null) continue;
            
            // 插值更新位置和旋转
            Transform avatarTransform = user.avatarInstance.transform;
            
            avatarTransform.position = Vector3.Lerp(
                avatarTransform.position,
                user.lastData.position,
                Time.deltaTime * 10f
            );
            
            avatarTransform.rotation = Quaternion.Slerp(
                avatarTransform.rotation,
                user.lastData.rotation,
                Time.deltaTime * 10f
            );
            
            // 更新动画参数
            if (user.lastData.animationParams != null)
            {
                UpdateAvatarAnimation(user.avatarInstance, user.lastData.animationParams);
            }
        }
    }
    
    /// <summary>
    /// 更新虚拟形象动画
    /// </summary>
    void UpdateAvatarAnimation(GameObject avatar, Dictionary<string, float> params_)
    {
        Animator animator = avatar.GetComponent<Animator>();
        if (animator == null) return;
        
        foreach (var kvp in params_)
        {
            animator.SetFloat(kvp.Key, kvp.Value);
        }
    }
    
    /// <summary>
    /// 获取当前用户名
    /// </summary>
    string GetCurrentUsername()
    {
        // TODO: 从用户账户系统获取
        return "User_" + currentUserId.Substring(0, 6);
    }
    
    /// <summary>
    /// 获取当前虚拟形象ID
    /// </summary>
    string GetCurrentAvatarId()
    {
        // TODO: 从用户设置获取
        return "avatar_001";
    }
    
    /// <summary>
    /// 获取动画参数
    /// </summary>
    Dictionary<string, float> GetAnimationParameters()
    {
        Dictionary<string, float> params_ = new Dictionary<string, float>();
        
        ARAvatarController avatarController = FindObjectOfType<ARAvatarController>();
        if (avatarController != null)
        {
            Animator animator = avatarController.GetComponent<Animator>();
            if (animator != null)
            {
                // 获取当前动画状态参数
                // params_["speed"] = animator.GetFloat("Speed");
                // params_["direction"] = animator.GetFloat("Direction");
            }
        }
        
        return params_;
    }
    
    /// <summary>
    /// 加载虚拟形象预制体
    /// </summary>
    GameObject LoadAvatarPrefab(string avatarId)
    {
        // TODO: 从资源库或服务器加载
        return Resources.Load<GameObject>($"Avatars/{avatarId}");
    }
    
    /// <summary>
    /// 连接成功回调
    /// </summary>
    void OnConnected()
    {
        Debug.Log("已连接到服务器");
    }
    
    /// <summary>
    /// 断开连接回调
    /// </summary>
    void OnDisconnected()
    {
        Debug.Log("与服务器断开连接");
    }
    
    void OnDestroy()
    {
        if (wsClient != null)
        {
            wsClient.Disconnect();
        }
    }
}

/// <summary>
/// 简化的WebSocket客户端（需要实现完整版本）
/// </summary>
public class WebSocketClient
{
    public System.Action<string> OnMessage;
    public System.Action OnConnect;
    public System.Action OnDisconnect;
    
    private string url;
    private bool isConnected;
    
    public WebSocketClient(string url)
    {
        this.url = url;
    }
    
    public void Connect()
    {
        // TODO: 实现WebSocket连接
        // 可以使用NativeWebSocket或其他WebSocket库
        isConnected = true;
        OnConnect?.Invoke();
    }
    
    public void Disconnect()
    {
        isConnected = false;
        OnDisconnect?.Invoke();
    }
    
    public void Send(string message)
    {
        if (isConnected)
        {
            // TODO: 发送消息
        }
    }
    
    public bool IsConnected => isConnected;
}

