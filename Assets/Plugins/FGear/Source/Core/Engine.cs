// Copyright (C) Yunus Kara 2019-2024. All Rights Reserved.

using System;
using UnityEngine;

namespace FGear
{
    [System.Serializable]
    public class Engine : TelemetryDrawer
    {
        [SerializeField]
        AnimationCurve mTorqueCurve;
        [SerializeField]
        float mTorqueScale = 1f;
        [SerializeField]
        float mFrictionTorque = 50f;
        [SerializeField]
        float mIdleRpm = 1000f;
        [SerializeField]
        float mLimitRpm = 6500f;
        [SerializeField]
        float mLimiterTime = 100f;
        [SerializeField]
        float mEngineInertia = 0.25f;

        [NonSerialized]
        Vehicle mVehicle;
        [NonSerialized]
        Transmission mTransmission;
        bool mRunning = true;
        float mRpm = 0f;
        float mThrottle = 0f;
        float mLimiter = 0f;
        float mTorque = 0f;
        float mFeedbackRpm = 0f;
        float mPeakTorqueRpm = 0f;
        float mMatchRpm = 0f;
        float mMatchTime = 0f;
        float mMatchDelta = 0f;

        #region getters & setters
        public AnimationCurve getTorqueCurve() { return mTorqueCurve; }
        public float getIdleRpm() { return mIdleRpm; }
        public float getLimitRpm() { return mLimitRpm; }
        public float getLimiterTime() { return mLimiterTime; }
        public float getEngineInertia() { return mEngineInertia; }
        public float getFrictionTorque() { return mFrictionTorque; }
        public float getRpm() { return mRpm; }
        public float getFeedbackRpm() { return mFeedbackRpm; }
        public float getPeakTorqueRpm() { return mPeakTorqueRpm; }
        public float getThrottle() { return mThrottle; }
        public float getTorqueScale() { return mTorqueScale; }
        public float getTorque() { return mTorque; }
        public float getRpmRatio() { return mRpm / mLimitRpm; }
        public void setTorqueCurve(AnimationCurve c) { mTorqueCurve = c; }
        public void setTorqueScale(float f) { mTorqueScale = f; }
        public void setIdleRpm(float f) { mIdleRpm = f; }
        public void setLimitRpm(float f) { mLimitRpm = f; }
        public void setLimiterTime(float f) { mLimiterTime = f; }
        public void setEngineInertia(float f) { mEngineInertia = f; }
        public void setFrictionTorque(float f) { mFrictionTorque = f; }
        public void setLimiter(float l) { mLimiter = l; }
        public void setRpm(float r) { mRpm = r; }
        public void resetRpm() { mRpm = mIdleRpm; }
        public bool isRunning() { return mRunning; }
        public bool isLimiterOn() { return mLimiter > 0f; }
        #endregion

        public void init(Vehicle v)
        {
            if (mTorqueCurve == null)
            {
                mTorqueCurve = new AnimationCurve();
                mTorqueCurve.AddKey(0f, 0f);
                mTorqueCurve.AddKey(1000f, 75);
                mTorqueCurve.AddKey(4000f, 150f);
                mTorqueCurve.AddKey(6000, 100);
            }

            mVehicle = v;
            mTransmission = v.getTransmission();
            mRpm = mIdleRpm;

            calculatePeakTorqueRpm();
            initTelemetryWindow();
        }
        
        public void myFixedUpdate(float dt)
        {
            //rev matching
            if (mMatchTime > 0.0f)
            {
                if (mMatchTime < dt) mRpm = mMatchRpm;
                else mRpm += dt * mMatchDelta;
                mMatchTime -= dt;
            }

            //pedal acceleration
            float angularAcc = 0.0f;
            bool hasThrottle = mThrottle > 0.0f;
            float frictionTorque = (mRunning ? getRpmRatio() : 1.0f) * mFrictionTorque;
            if (!hasThrottle || mLimiter > 0f) angularAcc = -frictionTorque / mEngineInertia;
            else angularAcc = (mTorque - frictionTorque) / mEngineInertia;
            float angularVel = angularAcc * dt;
            float rpmVel1 = angularVel * Utility.rads2Rpm;

            //update rpm
            if (mMatchTime <= 0.0f) mRpm += rpmVel1;

            //apply limits
            if (mRunning && mRpm < mIdleRpm && rpmVel1 < 0.0f) mRpm -= rpmVel1;
            if (mRpm > mLimitRpm) { mRpm = mLimitRpm; mLimiter = mLimiterTime / 1000f; }
            else if (mRpm < 0.0f) mRpm = 0.0f;
            if (mLimiter > 0f) mLimiter -= dt;

            //torque with pedal, friction without pedal
            mTorque = hasThrottle ? mThrottle * mTorqueCurve.Evaluate(mRpm) : -frictionTorque;
            
            //scale friction torque
            //this prevents jittery behavior when wheels are close to 0 rpm
            if (mTorque == -frictionTorque)
            {
                bool transOn = mTransmission.getCurGear() != 0 && mTransmission.getClutchState() != 0f;
                if (transOn && mFeedbackRpm != 0f)
                {
                    mTorque *= Mathf.Clamp(mFeedbackRpm / mIdleRpm, -1f, 1f);
                }
            }

            //finalize
            mTorque *= mTorqueScale;
        }

        public void setFeedback(float dt, float rpm, float torque)
        {
            //override FeedbackTorque acc. to clutch
            float clutchPower = mTransmission.getClutchState();
            torque *= clutchPower;

            //feedback drive
            float clampedRpm = Mathf.Clamp(rpm, mRunning ? mIdleRpm : 0.0f, mLimitRpm);
            float sign = Math.Sign(clampedRpm - mRpm); //!signum
            float totalTorque = sign * Mathf.Abs(torque);
            float angularAcc = totalTorque / mEngineInertia;
            float angularVel = angularAcc * dt;
            float rpmVel2 = angularVel * Utility.rads2Rpm;
            if (mLimiter > 0 || mMatchTime > 0.0f) rpmVel2 = 0f;

            //alter feedback drive to avoid overshoots and take clutch into account
            float deltaRpm = Mathf.Abs(clampedRpm - mRpm);
            if (Mathf.Abs(rpmVel2) > deltaRpm)
            {
                rpmVel2 = Mathf.Sign(rpmVel2) * deltaRpm * clutchPower;
            }

            //update rpm
            mRpm += rpmVel2;
            mFeedbackRpm = rpm;
        }

        public void setThrottle(float pedal)
        {
            mThrottle = mRunning ? pedal : 0.0f;
            //non zero throttle wakes up
            if (mThrottle != 0.0f && mVehicle.isSleeping())
            {
                mVehicle.wakeUp();
            }
        }

        public void setEngineRunning(bool b)
        {
            mRunning = b;
            mThrottle = 0.0f;
        }

        public void setRevMatching(float time, float rpm)
        {
            if (time > 0.0f)
            {
                mMatchTime = time;
                mMatchRpm = Mathf.Clamp(rpm, mIdleRpm, mLimitRpm);
                mMatchDelta = (mMatchRpm - mRpm) / time;
            }
            else mRpm = rpm;
        }

        //used for clutch assist
        public void calculatePeakTorqueRpm()
        {
            mPeakTorqueRpm = mIdleRpm;
            float maxTorque = 0.0f;
            for (float rpm = mIdleRpm; rpm <= mLimitRpm; rpm++)
            {
                float torque = mTorqueCurve.Evaluate(rpm);
                if (torque > maxTorque)
                {
                    maxTorque = torque;
                    mPeakTorqueRpm = rpm;
                }
            }
        }

        //return max power in kW
        public void calculateMaxPower(out float maxPower, out float maxPowerRpm)
        {
            maxPower = maxPowerRpm = 0f;
            for (float rpm = mIdleRpm; rpm <= mLimitRpm; rpm++)
            {
                float torque = mTorqueScale * mTorqueCurve.Evaluate(rpm);
                float power = torque * rpm / 9548.8f;
                if (power > maxPower)
                {
                    maxPower = power;
                    maxPowerRpm = rpm;
                }
            }
        }

        public void saveState(ref VehicleState state)
        {
            state.mRpm = mRpm;
            state.mLimiter = mLimiter;
            state.mFeedbackRpm = mFeedbackRpm;
        }

        public void loadState(VehicleState state)
        {
            mRpm = state.mRpm;
            mLimiter = state.mLimiter;
            mFeedbackRpm = state.mFeedbackRpm;
        }

        protected override void initTelemetryWindow()
        {
            mWinID = Utility.winIDs++;
            mWindowRect = new Rect(Screen.width - 180, 185, 175, 130);
        }

        public override void drawTelemetry()
        {
            mWindowRect = GUI.Window(mWinID, mWindowRect, uiWindowFunction, "Engine");
        }

        void uiWindowFunction(int windowID)
        {
            //current power
            float power = (mTorque * mRpm / 9548.8f) * Utility.kw2hp;

            GUI.DragWindow();
            GUI.contentColor = Utility.textColor;
            GUI.Label(new Rect(10, 20, 100, 25), "Rpm: " + mRpm.ToString("f0"));
            GUI.Label(new Rect(10, 40, 100, 25), "LimitRpm: " + mLimitRpm.ToString("f0"));
            GUI.Label(new Rect(10, 60, 100, 25), "Limiter: " + isLimiterOn());
            GUI.Label(new Rect(10, 80, 100, 25), "Torque: " + mTorque.ToString("f0") + " Nm");
            GUI.Label(new Rect(10, 100, 100, 25), "Power: " + power.ToString("f0") + " hp");
        }
    }
}