using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraLogic : Singleton<CameraLogic>
{
    //public static CameraLogic instance;
    public Transform target;
    public float moveSpeed;

    private bool bigMapActive;
    // Exposed for LevelManager: ESC closes the big map instead of opening the pause menu.
    public bool IsBigMapActive { get { return bigMapActive; } }

    public Camera bigMapCamera, mainCamera;

    protected override void Awake()
    {
        base.Awake();
    }
    void Update()
    {
        transform.position = Vector3.MoveTowards(transform.position, new Vector3(target.position.x, target.position.y, -10), moveSpeed * Time.deltaTime);

        if (Input.GetKeyDown(KeyCode.M))
        {
            if (!bigMapActive)
            {
                //¼¤»îbigmap
                ActivateBigMap();
            }
            else
            {
                DeactivateBigMap();
            }

        }
    }
    // Called by LevelManager when ESC is pressed while the big map is open.
    public void CloseBigMap()
    {
        if (bigMapActive)
        {
            DeactivateBigMap();
        }
    }

    public void ChangeTarget(Transform newTarget)
    {
        target = newTarget;
    }
    private void ActivateBigMap()
    {
        if (!LevelManager.Instance.isPause)
        {

            bigMapActive = true;

            bigMapCamera.enabled = true;
            mainCamera.enabled = false;

            PlayerLogic.Instance.canMove = false;

            Time.timeScale = 0f;

            UILogic.Instance.mapImage.SetActive(false);

            UILogic.Instance.bigMapText.SetActive(true);
        }
    }
    private void DeactivateBigMap()
    {
        if (!LevelManager.Instance.isPause)
        {

            bigMapActive = false;

            bigMapCamera.enabled = false;
            mainCamera.enabled = true;

            PlayerLogic.Instance.canMove = true;

            Time.timeScale = 1;

            UILogic.Instance.mapImage.SetActive(true);

            UILogic.Instance.bigMapText.SetActive(false) ;
        }
    }
}
