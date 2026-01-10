using UnityEngine;

public interface IDice
{
    FaceReward CurrentTopFaceReward { get; }
    bool IsLocked { get; set; }
    bool IsSelectedForReroll { get; set; }
    bool IsStopped { get; }
    void ApplyForce(Vector3 force, Vector3 torque);
    void ResetPhysics();
}