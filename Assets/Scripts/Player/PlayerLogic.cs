using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerLogic : MonoBehaviour
{
    //单例模式
    public static PlayerLogic Instance;

    private Vector3 moveInput;
    private Vector3 mouseInput;
    private Vector3 screenPoint;
    public float moveSpeed;
    private float activeMoveSpeed;//真正的运动速度
    public bool canMove;

    private Rigidbody2D rigi;

    public GameObject gunHand;
    public Transform gunTrans;
    [HideInInspector]public Animator ani;
    public SpriteRenderer spriteR;
    [Header("冲刺技能")]
    public float dashTimeLength;
    public float dashSpeed;
    private float dashCounter;
    public float dashCoolTime;
    private float dashCoolCounter;
    public int dashInvincibility;

    public List<Gun> availableWeapons = new List<Gun>();
    [HideInInspector]
    public int currentGun;

    private void Awake()
    {
        Instance = this;

        DontDestroyOnLoad(gameObject);
    }
    void Start()
    {
        rigi = GetComponent<Rigidbody2D>();
        ani = GetComponent<Animator>();

        activeMoveSpeed = moveSpeed;

        // 给 Pistol 系列武器挂上电磁炮发射器（Q 键发射贯穿光束）
        // 角色开局自带的枪是内嵌在角色 Prefab 里的，不经过 Pistol.prefab，故在此动态挂载
        foreach (Gun weapon in availableWeapons)
        {
            if (weapon != null && (weapon.weaponName == "Pistol" || weapon.weaponName == "Gun_Pistol"))
            {
                if (weapon.GetComponent<RailgunLauncher>() == null)
                {
                    weapon.gameObject.AddComponent<RailgunLauncher>();
                }
            }
        }

        // Tom 专属 E 技能：冰冻地裂。角色切换时会实例化新 Player，故在此按名字动态挂载
        if (gameObject.name.Contains("Tom") && GetComponent<FrostSkill>() == null)
        {
            gameObject.AddComponent<FrostSkill>();
        }

        if (UILogic.Instance != null && availableWeapons.Count > 0)
        {
            UILogic.Instance.currenWeapon.sprite = availableWeapons[currentGun].weaponUI;
            UILogic.Instance.weaponText.text = availableWeapons[currentGun].weaponName;
        }

    }

    // Update is called once per frame
    void Update()
    {

        if (canMove && LevelManager.Instance != null && !LevelManager.Instance.isPause)
        {
            rigi.bodyType = RigidbodyType2D.Dynamic;

            moveInput.x = Input.GetAxisRaw("Horizontal");
            moveInput.y = Input.GetAxisRaw("Vertical");//获取键盘输入

            moveInput.Normalize();//对输入的向量单位化，保证速度的一致

            //transform.position = transform.position + new Vector3(moveInput.x*moveSpeed*Time.deltaTime, moveInput.y*moveSpeed*Time.deltaTime, 0);

            //在屏幕坐标系下，进行计算
            mouseInput = Input.mousePosition;
            screenPoint = Camera.main.WorldToScreenPoint(transform.position);

            Vector2 offset = new Vector2(mouseInput.x - screenPoint.x, mouseInput.y - screenPoint.y);
            float angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;//弧度转换为角度
            gunTrans.rotation = Quaternion.Euler(0, 0, angle);//赋值给枪的旋转

            Direction();//人物的翻转

            //人物动画
            if (moveInput != Vector3.zero)
            {
                ani.SetBool("isMoving", true);
            }
            else
            {
                ani.SetBool("isMoving", false);
            }

            //冲刺技能的计时
            if (dashCounter > 0)
            {
                dashCounter -= Time.deltaTime;
                if (dashCounter <= 0)//技能释放完毕
                {
                    //实现参数上的变化
                    activeMoveSpeed = moveSpeed;
                    dashCoolCounter = dashCoolTime;
                }
            }

            if (dashCoolCounter > 0)
            {
                dashCoolCounter -= Time.deltaTime;
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                Dash();
            }

            //切换武器的调用
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                if (availableWeapons.Count > 0)
                {
                    currentGun++;
                    if (currentGun >= availableWeapons.Count)
                    {
                        currentGun = 0;
                    }
                    SwitchWeapon();
                }
                else
                {
                    Debug.LogError("Player has no weapons!");
                }
            }
        }
        else//canMove==false
        {
            rigi.bodyType = RigidbodyType2D.Static;
            ani.SetBool("isMoving", false);
        }


    }
    private void FixedUpdate()
    {
        rigi.velocity = activeMoveSpeed * moveInput;
    }
    private void Direction()
    {
        if (mouseInput.x > screenPoint.x)
        {
            transform.localScale = Vector3.one;
            gunTrans.localScale = Vector3.one;
        }
        else
        {
            transform.localScale = new Vector3(-1, 1, 1);
            gunTrans.localScale = new Vector3(-1, -1, 1);
        }
    }
    private void Dash()//技能的冷却  释放
    {
        if (dashCoolCounter <= 0 && dashCounter <= 0)
        {
            ani.SetTrigger("dash");

            activeMoveSpeed = dashSpeed;
            dashCounter = dashTimeLength;

            //无敌状态
            PlayerHealthManager.Instance.MakeInvincible(dashInvincibility);
        }

    }

    public void SwitchWeapon()
    {
        foreach (Gun gun in availableWeapons)
        {
            gun.gameObject.SetActive(false);
        }
        availableWeapons[currentGun].gameObject.SetActive(true);//完成武器实例的切换

        UILogic.Instance.currenWeapon.sprite = availableWeapons[currentGun].weaponUI;
        UILogic.Instance.weaponText.text = availableWeapons[currentGun].weaponName;


    }
}
