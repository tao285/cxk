using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectPool
{
    //基本功能：1 从池中取出指定类型的对象 2 回收对象到池中
    private static ObjectPool instance;
    public static ObjectPool Instance
    {
        get
        {
            if (instance == null)
            {
                instance = new ObjectPool();
            }
            return instance;
        }

    }
    private  Dictionary<string, Queue<GameObject>> objectPool = new Dictionary<string, Queue<GameObject>>();
    //记录已经回收进池中的对象，避免同一个对象被重复加入队列
    private HashSet<GameObject> pooledObjects = new HashSet<GameObject>();
    //物体的名字作为key 物体作为value
    private GameObject pool;//父物体

    //实例化出来的物体名字会带有"(Clone)"，统一去掉后再作为key
    private string GetKey(GameObject prefab)
    {
        return prefab.name.Replace("(Clone)", string.Empty);
    }

    //对象池的父物体 可能随场景切换被销毁 这里重新创建
    private void EnsurePool()
    {
        if (pool == null)
        {
            pool = new GameObject("ObjectPool");
        }
    }

    //创建子对象池，因为有很多不同类的物体
    private GameObject GetChildrenPool(string _name)
    {
        Transform childrenPool = pool.transform.Find(_name + "Pool");
        if (childrenPool == null)
        {
            childrenPool = new GameObject(_name + "Pool").transform;//子对象池不存在时 创建新的
            childrenPool.SetParent(pool.transform);
        }
        return childrenPool.gameObject;
    }

    public void PushObject(GameObject prefab)//将对象添加入对象池
    {
        if (prefab == null || pooledObjects.Contains(prefab))//物体已被销毁或已经回收过
        {
            return;
        }
        //通过name查找到物体
        string _name = GetKey(prefab);
        if (!objectPool.ContainsKey(_name))//初始化
        {
            objectPool.Add(_name, new Queue<GameObject>());//创建新的对象池
        }
        objectPool[_name].Enqueue(prefab);
        pooledObjects.Add(prefab);
        prefab.SetActive(false);

    }
    public GameObject GetObject(GameObject prefab)
    {
        if (prefab == null)
        {
            return null;
        }

        EnsurePool();

        string _name = GetKey(prefab);
        if (!objectPool.ContainsKey(_name))//初始化
        {
            objectPool.Add(_name, new Queue<GameObject>());//创建新的对象池
        }

        GameObject _object = null;
        //跳过已经被销毁的对象 例如切换场景后池子里的物体被销毁
        while (objectPool[_name].Count > 0)
        {
            GameObject candidate = objectPool[_name].Dequeue();
            pooledObjects.Remove(candidate);
            if (candidate != null)
            {
                _object = candidate;
                break;
            }
        }

        if (_object == null)//判断当取物体时如果该对象池中没有该物体
        {
            _object = GameObject.Instantiate(prefab);//实例化新的对象
            _object.transform.SetParent(GetChildrenPool(_name).transform);//将新的对象添加进子对象池
        }

        //Debug.Log("before"+objectPool[prefab.name].Count);
        _object.SetActive(true);

        //Debug.Log("after" + objectPool[prefab.name].Count);
        return _object;
    }



}
