// Copyright (C) Yunus Kara 2019-2024. All Rights Reserved.

//#define PUN2_INSTALLED
using System.Collections.Generic;
using UnityEngine;
using FGear;
#if (PUN2_INSTALLED)
using Photon.Pun;
using Photon.Realtime;
#endif

//To use this class 
//1-install "PUN2-Free" from assetstore (tested with v2.15)
//2-create a pun account or use existing one -> setup pun-project after install
//3-uncomment line3 : #define PUN2_INSTALLED
//4-also check NetworkSample.cs

#if (PUN2_INSTALLED)
[RequireComponent(typeof(PhotonView)), DisallowMultipleComponent]
public class NetworkSync : MonoBehaviourPunCallbacks, IPunObservable
#else
public class NetworkSync : MonoBehaviour
#endif
{
    class State
    {
        public Vector3 pos;
        public Quaternion rot;
        public Vector3 vel;
        public Vector3 avel;
        public double time;
    }

    public class InputState
    {
        public InputState(float ei, float bi, float si, float ci, int gi, bool hbi)
        {
            engine = ei;
            brake = bi;
            steer = si;
            clutch = ci;
            gearbox = gi;
            handbrake = hbi;
        }

        public bool isSame(InputState s)
        {
            return engine == s.engine && brake == s.brake && steer == s.steer &&
                   clutch == s.clutch && gearbox == s.gearbox && handbrake == s.handbrake;
        }

        public float engine = 0f;
        public float brake = 0f;
        public float steer = 0f;
        public float clutch = 0f;
        public int gearbox = 0;
        public bool handbrake = false;
    }

    [SerializeField]
    Vehicle Vehicle;
    [SerializeField]
    AnimationCurve LocationErrorCurve;
    [SerializeField]
    AnimationCurve RotationErrorCurve;
    [SerializeField]
    AnimationCurve CollisionBlendingCurve;
    [SerializeField]
    float MinCollisionBlendingSpeed = 15.0f;

#if (PUN2_INSTALLED)
    //components
    Rigidbody mBody;

    //network serialized input
    InputState mLastInput;

    //snapshot for interpolation
    State mLastSnap;

    //current time
    double mTime = 0.0;

    //dead reckoning
    float mExtraTime;
    Vector3 mExtraPos, mExtraJPos, mLastPos;
    Quaternion mExtraRot, mExtraJRot, mLastRot;
    Vector3 mV0, mAcc, mLastAcc, mLastV0;

    //collision blending
    float mCollisionTime = 1.0f;
    float mCollisionErrorTime = 1.0f;

    //getters & setters
    public double getTime() { return mTime; }
    public Rigidbody getBody() { return mBody; }
    public InputState getLastInput() { return mLastInput; }

    void Awake()
    {
        if (Vehicle == null)
        {
            Vehicle = gameObject.GetComponent<Vehicle>();
        }
        photonView.Owner.TagObject = this;
        mBody = GetComponent<Rigidbody>();

        //input for sending and receiving
        mLastInput = new InputState(0.0f, 0.0f, 0.0f, 0.0f, 0, false);

        //snapshot for interpolation
        if (!photonView.IsMine)
        {
            mLastSnap = new State();
            mLastSnap.pos = mBody.position;
            mLastSnap.rot = mBody.rotation;
            //dead reckoning vars
            mExtraPos = mBody.position;
            mExtraRot = mBody.rotation;
            mExtraJPos = mExtraPos;
            mExtraJRot = mExtraRot;
            mLastPos = mExtraPos;
            mLastRot = mExtraRot;
        }

        //no ui for client vehicle
        GetComponent<GaugeUI>().enabled = photonView.IsMine;

        //we will manually update inputs
        Vehicle.setUpdateInputs(false);

        //no read input, we will read from buffers
        Vehicle.getStandardInput().setReadInputs(false);

        //attach camera to own car
        if (photonView.IsMine)
        {
            OrbitCamera cam = gameObject.GetComponent<OrbitCamera>();
            if (cam == null) cam = gameObject.AddComponent<OrbitCamera>();
            cam.setTarget(transform);
            cam.setSpring(2.0f);
            cam.setDistance(5.0f);
        }

        //set name text
        GameObject nameObj = Utility.findChild(gameObject, "nameText");
        if (nameObj != null)
        {
            TextMesh nameText = nameObj.GetComponent<TextMesh>();
            nameText.text = photonView.Owner.NickName;
        }
    }

    void Start()
    {
        //do not leave curves empty
        if (LocationErrorCurve.length <= 1)
        {
            LocationErrorCurve.AddKey(0.0f, 0.0f);
            LocationErrorCurve.AddKey(0.5f, 0.1f);
            LocationErrorCurve.AddKey(1.0f, 1.0f);
        }

        //do not leave curves empty
        if (RotationErrorCurve.length <= 1)
        {
            RotationErrorCurve.AddKey(0.0f, 0.0f);
            RotationErrorCurve.AddKey(5.0f, 0.1f);
            RotationErrorCurve.AddKey(15.0f, 1.0f);
        }

        //do not leave curves empty
        if (CollisionBlendingCurve.length <= 1)
        {
            CollisionBlendingCurve.AddKey(0.0f, 0.0f);
            CollisionBlendingCurve.AddKey(0.5f, 0.1f);
            CollisionBlendingCurve.AddKey(1.0f, 1.0f);
        }
        //read collision error time
        else
        {
            mCollisionTime = CollisionBlendingCurve.keys[CollisionBlendingCurve.length - 1].time;
            mCollisionErrorTime = mCollisionTime;
        }

        //initial time sync
        mTime = PhotonNetwork.Time;
    }

    void Update()
    {
        //reset vehicle and call reset on others
        if (Input.GetKeyDown(KeyCode.R))
        {
            photonView.RPC("resetVehicle", RpcTarget.All);
        }
    }

    void FixedUpdate()
    {
        //update time, try to keep sync with server time
        mTime += Time.fixedDeltaTime;
        mTime += (PhotonNetwork.Time - mTime) * Time.fixedDeltaTime;

        syncInputs();

        //interpolation
        if (!photonView.IsMine)
        {
            //original transform
            Vector3 pos1 = mBody.position;
            Quaternion rot1 = mBody.rotation;

            //interpolated transform
            Vector3 pos = pos1;
            Quaternion rot = rot1;

            //calc. extrapolated transform
            getDeadReckoning(out pos, out rot, Time.fixedDeltaTime);

            //calc. error scale if there is an ongoing collision
            float errorScale = 1.0f;
            if (mCollisionTime < mCollisionErrorTime)
            {
                errorScale = CollisionBlendingCurve.Evaluate(mCollisionTime);
                mCollisionTime += Time.fixedDeltaTime;
            }

            //calc. transform errors
            float locationError = errorScale * Vector3.Distance(pos1, pos);
            float rotationError = errorScale * Quaternion.Angle(rot1, rot);

            //lerp between physics <-> extrapolated
            float positionWeight = LocationErrorCurve.Evaluate(locationError);
            float rotationWeight = RotationErrorCurve.Evaluate(rotationError);
            pos = Vector3.Lerp(pos1, pos, positionWeight);
            rot = Quaternion.Slerp(rot1, rot, rotationWeight);

            //apply
            mBody.MovePosition(pos);
            mBody.MoveRotation(rot);
        }
    }

    void syncInputs()
    {
        //store owners last input every tick
        if (photonView.IsMine)
        {
            //read inputs
            Vehicle.getStandardInput().getInputs();

            //store
            mLastInput.brake = Vehicle.getStandardInput().getBrakeRawInput();
            mLastInput.clutch = Vehicle.getStandardInput().getClutchRawInput();
            mLastInput.engine = Vehicle.getStandardInput().getEngineRawInput();
            mLastInput.gearbox = Vehicle.getStandardInput().getGearboxInput();
            mLastInput.handbrake = Vehicle.getStandardInput().getHandbrakeInput();
            mLastInput.steer = Vehicle.getStandardInput().getSteerRawInput();
        }
        //others read last input from network
        else
        {
            //use from last input
            InputState s = mLastInput;
            Vehicle.getStandardInput().setInputs(s.engine, s.brake, s.steer, s.clutch, s.gearbox, s.handbrake);
        }

        //update input
        Vehicle.getStandardInput().myUpdate(Time.fixedDeltaTime, true);
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            //owner sends input/transform/velocity
            if (photonView.IsMine)
            {
                NetworkSync ns = (NetworkSync)PhotonNetwork.LocalPlayer.TagObject;
                if (ns != null)
                {
                    //send input
                    InputState s = ns.getLastInput();
                    stream.SendNext(s.engine);
                    stream.SendNext(s.brake);
                    stream.SendNext(s.steer);
                    stream.SendNext(s.clutch);
                    stream.SendNext(s.gearbox);
                    stream.SendNext(s.handbrake);

                    //send transform
                    stream.SendNext(ns.getBody().position);
                    stream.SendNext(ns.getBody().rotation);

                    //send linear/angular velocity
                    stream.SendNext(ns.getBody().velocity);
                    stream.SendNext(ns.getBody().angularVelocity);

                    //send time
                    stream.SendNext(ns.getTime());
                }
            }
        }
        else if (stream.IsReading)
        {
            //others receive input/transform/velocity
            if (!photonView.IsMine)
            {
                NetworkSync ns = (NetworkSync)info.Sender.TagObject;
                if (ns != null)
                {
                    //receive input
                    float ei = (float)stream.ReceiveNext();
                    float bi = (float)stream.ReceiveNext();
                    float si = (float)stream.ReceiveNext();
                    float ci = (float)stream.ReceiveNext();
                    int gi = (int)stream.ReceiveNext();
                    bool hbi = (bool)stream.ReceiveNext();
                    ns.setLastInput(ei, bi, si, ci, gi, hbi);

                    //get pos/rot
                    Vector3 pos = (Vector3)stream.ReceiveNext();
                    Quaternion rot = (Quaternion)stream.ReceiveNext();

                    //get linear/angular velocity
                    Vector3 vel = (Vector3)stream.ReceiveNext();
                    Vector3 avel = (Vector3)stream.ReceiveNext();

                    //get time
                    double time = (double)stream.ReceiveNext();

                    //calc. lag
                    float lag = (float)(mTime - time);

                    //set received transform
                    ns.setLastSnap(pos, rot, vel, avel, time, lag);
                }
            }
        }
    }

    void setLastInput(float ei, float bi, float si, float ci, int gi, bool hbi)
    {
        mLastInput.engine = ei;
        mLastInput.brake = bi;
        mLastInput.steer = si;
        mLastInput.clutch = ci;
        mLastInput.gearbox = gi;
        mLastInput.handbrake = hbi;
    }

    void setLastSnap(Vector3 p, Quaternion q, Vector3 v, Vector3 av, double time, float lag)
    {
        //discard late packets
        double snapTime = time - mLastSnap.time;
        if (snapTime <= 0.0f)
        {
            return;
        }

        //need last velocity
        Vector3 lastVel = mLastSnap.vel;

        //get snapshot
        mLastSnap.pos = p;
        mLastSnap.rot = q;
        mLastSnap.vel = v;
        mLastSnap.avel = av;
        mLastSnap.time = time;

        //deadreckoning
        {
            //extrapolation
            mExtraTime = 0.0f;
            mExtraPos = mLastPos;
            mExtraRot = mLastRot;
            mV0 = mLastV0;
            //jitter fix
            const float lagLimit = 0.1f;
            float limitedLag = Mathf.Clamp(lag, 0.0f, lagLimit); //for vertical movement, acceleration and rotation
            Vector3 deltaPos = new Vector3(lag * v.x, limitedLag * v.y, lag * v.z);
            mExtraJPos = p + deltaPos;
            mExtraJRot = q;
            Utility.rotateQuat(ref mExtraJRot, limitedLag * av);
            //use previous to calculate acc.
            mAcc = (v - lastVel) / Mathf.Clamp((float)snapTime, 0.0f, lagLimit);
            //scale using previous acc.
            float accScale = Vector3.Dot(mAcc.normalized, mLastAcc.normalized);
            mLastAcc = mAcc;
            mAcc = Mathf.Max(0.0f, accScale) * mAcc;
            mAcc.y = 0.0f;
        }
    }

    void getDeadReckoning(out Vector3 pos, out Quaternion rot, float dt)
    {
        //increment time
        mExtraTime += dt;

        //normalised time
        float sendTime = 1.0f / PhotonNetwork.SendRate;
        float normTime = Mathf.Clamp01(mExtraTime / sendTime);

        //position
        {
            //find acceleration delta
            Vector3 accDx = 0.5f * mAcc * mExtraTime * mExtraTime;

            //velocity blending
            Vector3 Vb = mV0 + normTime * (mLastSnap.vel - mV0);

            //projecting from where we were
            Vector3 Pt = mExtraPos + mExtraTime * Vb + accDx;

            //projecting from last known
            Vector3 Pt1 = mExtraJPos + mExtraTime * mLastSnap.vel + accDx;

            //combined pos
            pos = Pt + normTime * (Pt1 - Pt);

            //calc. V0
            mLastV0 = (pos - mLastPos) / dt;
            mLastPos = pos;
        }

        //rotation
        {
            //impact of angular velocity
            Quaternion Rdt = Quaternion.identity;
            Utility.rotateQuat(ref Rdt, mExtraTime * mLastSnap.avel);

            //rotated from where we were
            Quaternion Rt = Rdt * mExtraRot;

            //rotated from last known
            Quaternion Rt1 = Rdt * mExtraJRot;

            //combined rot
            rot = Quaternion.Slerp(Rt, Rt1, normTime);
            mLastRot = rot;
        }
    }

    [PunRPC]
    void resetVehicle()
    {
        Vector3 pos = Vehicle.getPosition();
        Quaternion rot = Vehicle.getRotation();
        rot.eulerAngles = new Vector3(0, rot.eulerAngles.y, 0);
        Vehicle.reset(pos, rot);

        if (mLastSnap != null)
        {
            mLastSnap.time = mTime + 0.1f; //pause for an extra 100ms
            mLastSnap.pos = mExtraPos;
            mLastSnap.rot = mExtraRot;
            mLastSnap.vel = Vector3.zero;
            mLastSnap.avel = Vector3.zero;
        }

        mExtraTime = 0.0f;
        mExtraPos = pos;
        mExtraRot = rot;
        mExtraJPos = mExtraPos;
        mExtraJRot = mExtraRot;
        mLastPos = mExtraPos;
        mLastRot = mExtraRot;
        mV0 = mLastV0 = Vector3.zero;
        mAcc = mLastAcc = Vector3.zero;
    }

    //trigger a blend with physics on collision
    void OnCollisionEnter(Collision collision)
    {
        if (collision.relativeVelocity.magnitude > MinCollisionBlendingSpeed * Utility.kmh2ms && mCollisionTime > 0.5f)
        {
            mCollisionTime = 0.0f;
        }
    }
#endif
}