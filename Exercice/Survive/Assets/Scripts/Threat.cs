using UnityEngine;

public class Threat : MonoBehaviour
{
    float hp = 100, timer;

    public void Hit(float n)
    {
        hp -= n;
        if (hp <= 0)
            Destroy(gameObject);
    }

    void Update()
    {
        var p = Survival.Instance;
        if (!p || p.Dead || p.Won)
            return;
        float d = Vector3.Distance(transform.position, p.transform.position);
        timer -= Time.deltaTime;
        if (d < 15 && d > 1.8f)
        {
            var v = p.transform.position - transform.position;
            v.y = 0;
            transform.position += v.normalized * 2.2f * Time.deltaTime;
        }
        if (d <= 1.8f && timer <= 0)
        {
            p.Hurt(12, true);
            timer = 1.5f;
        }
    }
}
