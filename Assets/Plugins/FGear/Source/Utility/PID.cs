using UnityEngine;

[System.Serializable]
public class PID
{
    [SerializeField]
    public float kp = 0.0f;
    [SerializeField]
    public float ki = 0.0f;
    [SerializeField]
    public float kd = 0.0f;

    private float prevError;
    private float P, I, D;

    public PID(float kp, float ki, float kd)
    {
        this.kp = kp;
        this.ki = ki;
        this.kd = kd;
    }

    public float getOutput(float currentError, float dt)
    {
        P = currentError;
        I += P * dt;
        D = (P - prevError) / dt;
        prevError = currentError;
        return P * kp + I * ki + D * kd;
    }
}