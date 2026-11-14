using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace motioncapture
{
    [DefaultExecutionOrder(100)]
    public class ReplayAvatar : MonoBehaviour
    {
        public const string AvatarPrefabPath = "Assets/DenysAlmaral/CityPeople/Prefabs/city/casual_Male_G.prefab";
        const int HiddenFromPlayerLayer = 31;
        const float NeckOffset = 0.1f;
        const float WristOffset = 0.08f;
        const float BodyTurnSpeed = 3f;

        Animator avatar;
        Transform head, leftTarget, rightTarget;
        Quaternion headOffset, leftOffset, rightOffset;
        Transform eyes, leftController, rightController;
        XROrigin origin;

        void Start()
        {
            var instance = Instantiate(LoadAvatarPrefab());
            instance.SetActive(false);
            DontDestroyOnLoad(instance);
            foreach (var behaviour in instance.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(behaviour);
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true)) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var child in instance.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = HiddenFromPlayerLayer;

            avatar = instance.GetComponentInChildren<Animator>();
            avatar.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            head = avatar.GetBoneTransform(HumanBodyBones.Head);
            headOffset = head.rotation;

            var rig = new GameObject("Rig").AddComponent<Rig>();
            rig.transform.SetParent(avatar.transform, false);
            (leftTarget, leftOffset) = AddArm(rig, -1, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            (rightTarget, rightOffset) = AddArm(rig, 1, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            avatar.gameObject.AddComponent<RigBuilder>().layers.Add(new RigLayer(rig));

            instance.SetActive(true);
        }

        static GameObject LoadAvatarPrefab()
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(AvatarPrefabPath);
#else
            return null;
#endif
        }

        (Transform target, Quaternion offset) AddArm(Rig rig, float side, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones hand)
        {
            var ik = new GameObject("ArmIK").AddComponent<TwoBoneIKConstraint>();
            ik.transform.SetParent(rig.transform, false);
            ik.data.root = avatar.GetBoneTransform(upper);
            ik.data.mid = avatar.GetBoneTransform(lower);
            ik.data.tip = avatar.GetBoneTransform(hand);
            ik.data.target = new GameObject("HandTarget").transform;
            ik.data.target.SetParent(transform, false);
            ik.data.hint = new GameObject("ElbowHint").transform;
            ik.data.hint.SetParent(avatar.transform, false);
            ik.data.hint.localPosition = new Vector3(0.3f * side, 1f, -0.4f);
            ik.data.targetPositionWeight = ik.data.targetRotationWeight = ik.data.hintWeight = 1f;

            var forearm = ik.data.tip.position - ik.data.mid.position;
            var offset = Quaternion.Inverse(Quaternion.LookRotation(forearm, Vector3.up)) * ik.data.tip.rotation;
            return (ik.data.target, offset);
        }

        void Update()
        {
            if (!origin) FindRig();
            if (!origin) return;

            var body = Quaternion.Slerp(avatar.transform.rotation, Quaternion.Euler(0f, eyes.eulerAngles.y, 0f), 1f - Mathf.Exp(-BodyTurnSpeed * Time.deltaTime));
            var floor = new Vector3(eyes.position.x, origin.transform.position.y, eyes.position.z);
            avatar.transform.SetPositionAndRotation(floor - body * Vector3.forward * NeckOffset, body);

            PlaceHand(leftController, leftTarget, leftOffset);
            PlaceHand(rightController, rightTarget, rightOffset);
        }

        void LateUpdate()
        {
            if (eyes) head.rotation = eyes.rotation * headOffset;
        }

        static void PlaceHand(Transform controller, Transform target, Quaternion offset) =>
            target.SetPositionAndRotation(controller.position - controller.forward * WristOffset, controller.rotation * offset);

        void FindRig()
        {
            origin = FindAnyObjectByType<XROrigin>();
            if (!origin) return;
            eyes = origin.Camera.transform;
            origin.Camera.cullingMask &= ~(1 << HiddenFromPlayerLayer);
            foreach (var child in origin.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "LeftHand") leftController = child;
                if (child.name == "RightHand") rightController = child;
            }
        }
    }
}
