using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpriteSortOrder : MonoBehaviour
{
    //根据y轴大小 排序Sorting
    private SpriteRenderer Sr;

    private void Awake()
    {
        Sr = GetComponent<SpriteRenderer>();

        Sr.sortingOrder = Mathf.RoundToInt(transform.position.y * -10f);
    }
}
