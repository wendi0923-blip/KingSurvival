using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 손님 NPC 연출. 치킨이 일정 개수 팔릴 때마다 손님 길 입구에서 손님 1명을 내보낸다.
/// 손님은 판매·게임에 영향이 없고 충돌도 없다. 동시에 나온 손님이 상한이면 새로 만들지 않는다.
/// </summary>
public class CustomerSpawner : MonoBehaviour
{
    [SerializeField] private int salesPerCustomer = 3;
    [SerializeField] private int maxCustomers = 3;

    [Header("길")]
    [Tooltip("손님 길 입구. 비우면 이 오브젝트 위치")]
    [SerializeField] private Transform entrance;
    [Tooltip("판매점 앞 멈추는 자리")]
    [SerializeField] private Transform stopPoint;

    [Header("손님")]
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float waitTime = 1f;
    [Tooltip("비우면 기본 캡슐")]
    [SerializeField] private GameObject customerPrefab;
    [SerializeField] private Material customerMaterial;

    [Header("참조 (비우면 씬에서 찾음)")]
    [SerializeField] private SalesShop salesShop;

    private readonly List<Customer> active = new List<Customer>();
    private int salesCount;

    void Start()
    {
        if (salesShop == null) salesShop = FindFirstObjectByType<SalesShop>();
        if (salesShop != null) salesShop.Sold += OnSold;
    }

    void OnDestroy()
    {
        if (salesShop != null) salesShop.Sold -= OnSold;
    }

    void OnSold()
    {
        salesCount++;
        if (salesPerCustomer <= 0 || salesCount % salesPerCustomer != 0) return;

        active.RemoveAll(c => c == null);
        if (active.Count >= maxCustomers || stopPoint == null) return;

        active.Add(Spawn());
    }

    Customer Spawn()
    {
        Vector3 start = (entrance != null ? entrance : transform).position;
        GameObject go;
        if (customerPrefab != null)
        {
            go = Instantiate(customerPrefab, start, Quaternion.identity, transform);
            foreach (Collider c in go.GetComponentsInChildren<Collider>()) Destroy(c);
        }
        else
        {
            go = new GameObject();
            go.transform.SetParent(transform, false);
            go.transform.position = start;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.8f, 0.7f);
            if (customerMaterial != null) body.GetComponent<Renderer>().sharedMaterial = customerMaterial;
        }
        go.name = "Customer";

        Customer customer = go.GetComponent<Customer>();
        if (customer == null) customer = go.AddComponent<Customer>();
        customer.Init(start, stopPoint.position, walkSpeed, waitTime);
        return customer;
    }
}
