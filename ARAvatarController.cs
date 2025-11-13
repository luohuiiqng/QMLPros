using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// AR虚拟形象控制器
/// 负责在AR环境中显示和管理用户的虚拟玩偶形象
/// </summary>
public class ARAvatarController : MonoBehaviour
{
    [Header("AR组件")]
    public ARCameraManager arCameraManager;
    public ARSessionOrigin sessionOrigin;
    
    [Header("虚拟形象")]
    public GameObject avatarPrefab; // 虚拟玩偶预制体
    public Transform avatarParent; // 形象父对象
    
    [Header("追踪设置")]
    public float trackingDistance = 2.0f; // 形象显示距离
    public bool followUser = true; // 是否跟随用户
    
    private GameObject currentAvatar;
    private ARPlaneManager planeManager;
    private bool isAvatarSpawned = false;
    
    void Start()
    {
        // 初始化AR组件
        InitializeAR();
        
        // 加载用户虚拟形象
        LoadUserAvatar();
    }
    
    void Update()
    {
        // 更新虚拟形象位置
        if (currentAvatar != null && followUser)
        {
            UpdateAvatarPosition();
        }
        
        // 处理手势输入
        HandleGestureInput();
    }
    
    /// <summary>
    /// 初始化AR系统
    /// </summary>
    void InitializeAR()
    {
        if (arCameraManager == null)
        {
            arCameraManager = FindObjectOfType<ARCameraManager>();
        }
        
        if (sessionOrigin == null)
        {
            sessionOrigin = FindObjectOfType<ARSessionOrigin>();
        }
        
        planeManager = FindObjectOfType<ARPlaneManager>();
        
        // 请求摄像头权限
        if (Application.platform == RuntimePlatform.Android)
        {
            Application.RequestUserAuthorization(UserAuthorization.WebCam);
        }
    }
    
    /// <summary>
    /// 加载用户的虚拟形象
    /// </summary>
    void LoadUserAvatar()
    {
        if (avatarPrefab == null)
        {
            Debug.LogError("Avatar Prefab未设置！");
            return;
        }
        
        // 从服务器或本地加载用户自定义形象
        // 这里简化处理，直接实例化预制体
        SpawnAvatar();
    }
    
    /// <summary>
    /// 生成虚拟形象
    /// </summary>
    void SpawnAvatar()
    {
        if (isAvatarSpawned) return;
        
        // 计算生成位置（用户前方）
        Vector3 spawnPosition = CalculateSpawnPosition();
        
        // 实例化虚拟形象
        currentAvatar = Instantiate(avatarPrefab, spawnPosition, Quaternion.identity, avatarParent);
        
        // 初始化形象组件
        InitializeAvatarComponents();
        
        isAvatarSpawned = true;
        
        Debug.Log($"虚拟形象已生成在位置: {spawnPosition}");
    }
    
    /// <summary>
    /// 计算虚拟形象的生成位置
    /// </summary>
    Vector3 CalculateSpawnPosition()
    {
        // 获取AR摄像头位置
        Transform cameraTransform = arCameraManager.transform;
        
        // 在摄像头前方生成
        Vector3 forward = cameraTransform.forward;
        forward.y = 0; // 保持水平
        forward.Normalize();
        
        Vector3 position = cameraTransform.position + forward * trackingDistance;
        position.y = cameraTransform.position.y - 0.5f; // 稍微降低高度
        
        return position;
    }
    
    /// <summary>
    /// 更新虚拟形象位置（跟随用户）
    /// </summary>
    void UpdateAvatarPosition()
    {
        Transform cameraTransform = arCameraManager.transform;
        
        // 计算目标位置
        Vector3 forward = cameraTransform.forward;
        forward.y = 0;
        forward.Normalize();
        
        Vector3 targetPosition = cameraTransform.position + forward * trackingDistance;
        targetPosition.y = cameraTransform.position.y - 0.5f;
        
        // 平滑移动
        currentAvatar.transform.position = Vector3.Lerp(
            currentAvatar.transform.position,
            targetPosition,
            Time.deltaTime * 2.0f
        );
        
        // 面向用户
        Vector3 lookDirection = cameraTransform.position - currentAvatar.transform.position;
        lookDirection.y = 0;
        if (lookDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
            currentAvatar.transform.rotation = Quaternion.Slerp(
                currentAvatar.transform.rotation,
                targetRotation,
                Time.deltaTime * 3.0f
            );
        }
    }
    
    /// <summary>
    /// 初始化虚拟形象组件
    /// </summary>
    void InitializeAvatarComponents()
    {
        // 添加动画控制器
        Animator animator = currentAvatar.GetComponent<Animator>();
        if (animator == null)
        {
            animator = currentAvatar.AddComponent<Animator>();
        }
        
        // 添加身体追踪组件
        BodyTrackingController bodyTracking = currentAvatar.GetComponent<BodyTrackingController>();
        if (bodyTracking == null)
        {
            bodyTracking = currentAvatar.AddComponent<BodyTrackingController>();
        }
        
        // 添加面部表情组件
        FacialExpressionController facialController = currentAvatar.GetComponent<FacialExpressionController>();
        if (facialController == null)
        {
            facialController = currentAvatar.AddComponent<FacialExpressionController>();
        }
    }
    
    /// <summary>
    /// 处理手势输入
    /// </summary>
    void HandleGestureInput()
    {
        // 检测点击手势（简化示例）
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                // 射线检测
                Ray ray = arCameraManager.GetComponent<Camera>().ScreenPointToRay(touch.position);
                RaycastHit hit;
                
                if (Physics.Raycast(ray, out hit))
                {
                    // 如果点击到虚拟形象，触发交互
                    if (hit.collider.gameObject == currentAvatar)
                    {
                        OnAvatarTouched();
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// 虚拟形象被触摸时的回调
    /// </summary>
    void OnAvatarTouched()
    {
        Debug.Log("虚拟形象被触摸！");
        
        // 触发动画或交互
        Animator animator = currentAvatar.GetComponent<Animator>();
        if (animator != null)
        {
            animator.SetTrigger("Wave");
        }
    }
    
    /// <summary>
    /// 更换虚拟形象
    /// </summary>
    public void ChangeAvatar(GameObject newAvatarPrefab)
    {
        if (currentAvatar != null)
        {
            Destroy(currentAvatar);
        }
        
        avatarPrefab = newAvatarPrefab;
        isAvatarSpawned = false;
        SpawnAvatar();
    }
    
    /// <summary>
    /// 设置形象可见性
    /// </summary>
    public void SetAvatarVisible(bool visible)
    {
        if (currentAvatar != null)
        {
            currentAvatar.SetActive(visible);
        }
    }
}

