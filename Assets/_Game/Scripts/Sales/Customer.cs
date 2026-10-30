using UnityEngine;

/// <summary>손님 NPC. 입구 → 판매점 앞까지 걷고, 잠깐 멈췄다가 입구로 돌아가 사라진다. 연출 전용.</summary>
public class Customer : MonoBehaviour
{
    enum Phase { ToShop, Waiting, Leaving }

    private Vector3 home;
    private Vector3 stop;
    private float speed;
    private float waitTimer;
    private Phase phase;

    public void Init(Vector3 entrance, Vector3 stopPoint, float walkSpeed, float waitTime)
    {
        home = entrance;
        stop = stopPoint;
        speed = walkSpeed;
        waitTimer = waitTime;
        phase = Phase.ToShop;
    }

    void Update()
    {
        switch (phase)
        {
            case Phase.ToShop:
                if (MoveTo(stop)) phase = Phase.Waiting;
                break;
            case Phase.Waiting:
                waitTimer -= Time.deltaTime;
                if (waitTimer <= 0f) phase = Phase.Leaving;
                break;
            case Phase.Leaving:
                if (MoveTo(home)) Destroy(gameObject);
                break;
        }
    }

    /// <summary>XZ로 목표까지 이동. 도착하면 true.</summary>
    bool MoveTo(Vector3 target)
    {
        Vector3 to = target - transform.position;
        to.y = 0f;
        float step = speed * Time.deltaTime;
        if (to.magnitude <= step)
        {
            transform.position = new Vector3(target.x, transform.position.y, target.z);
            return true;
        }

        transform.position += to.normalized * step;
        transform.rotation = Quaternion.LookRotation(to, Vector3.up);
        return false;
    }
}
