using UnityEngine;

public class LockFlashlightArm : MonoBehaviour
{
    [Header("Xương cánh tay phải (từ Hierarchy của SecurityGuard_01)")]
    [SerializeField] private Transform rightArm;      // mixamorig:RightArm
    [SerializeField] private Transform rightForeArm;  // mixamorig:RightForeArm
    [SerializeField] private Transform rightHand;     // mixamorig:RightHand

    [Header("Góc xoay cố định (Local Euler Angles)")]
    [SerializeField] private Vector3 rightArmRot;
    [SerializeField] private Vector3 rightForeArmRot;
    [SerializeField] private Vector3 rightHandRot;

    [Header("Bật khi chỉnh lần đầu để giữ góc hiện tại lúc vừa Play")]
    [SerializeField] private bool captureOnStart = true;

    private void Start()
    {
        if (captureOnStart)
        {
            if (rightArm != null) rightArmRot = rightArm.localEulerAngles;
            if (rightForeArm != null) rightForeArmRot = rightForeArm.localEulerAngles;
            if (rightHand != null) rightHandRot = rightHand.localEulerAngles;
        }
    }

    private void LateUpdate()
    {
        if (rightArm != null) rightArm.localEulerAngles = rightArmRot;
        if (rightForeArm != null) rightForeArm.localEulerAngles = rightForeArmRot;
        if (rightHand != null) rightHand.localEulerAngles = rightHandRot;
    }
}