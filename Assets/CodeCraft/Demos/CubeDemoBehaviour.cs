using System.Collections;
using CodeCraft.Blocks.UI;
using CodeCraft.Blocks;
using CodeCraft.CustomBlocks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CodeCraft.Demos.CubeDemo
{
    /// <summary>
    /// Extends CodecraftObjectBehaviour and implements IBlockMotion and IBlockFire to demonstrate timed
    /// movement and projectile spawning.
    /// </summary>
    public class CubeDemoBehaviour : CodecraftObjectBehaviour, IBlockMotion, IBlockFire
    {
        public bool useLocalPosition;

        [Header("Fire")]
        public Vector3 fireOffset = new Vector3(-0.5f, 0, 0.7f);
        [Min(0.1f)] public float fireSpeed = 8f;
        [Min(0.1f)] public float fireLifetime = 2f;

        Vector3 initialWorldPosition;
        Vector3 initialLocalPosition;
        Quaternion initialRotation;

        void Awake()
        {
            initialWorldPosition = transform.position;
            initialLocalPosition = transform.localPosition;
            initialRotation = transform.localRotation;
        }

        public void Fire() => Fire(fireSpeed);

        public void Fire(float speed)
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Fire Sphere";
            sphere.transform.position = transform.TransformPoint(fireOffset);
            sphere.transform.localScale = Vector3.one * 0.24f;

            // Share the cube's material and override the color on this sphere only.
            var sphereRenderer = sphere.GetComponent<Renderer>();
            if (TryGetComponent<Renderer>(out var cubeRenderer))
                sphereRenderer.sharedMaterial = cubeRenderer.sharedMaterial;
            var colors = new MaterialPropertyBlock();
            colors.SetColor("_BaseColor", new Color(1f, 0.45f, 0.05f));
            sphereRenderer.SetPropertyBlock(colors);

            var body = sphere.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.linearVelocity = transform.forward * speed;
            Destroy(sphere, fireLifetime);
        }

        public IEnumerator MoveForward(double distance, CodecraftActionContext context)
        {
            Vector3 destination = transform.position + transform.forward * (float)distance;
            return MoveTo(destination, context, local: false);
        }

        public IEnumerator SetPositionX(double position, CodecraftActionContext context)
        {
            Vector3 destination = useLocalPosition ? transform.localPosition : transform.position;
            destination.x = (float)position;
            return MoveTo(destination, context, useLocalPosition);
        }

        IEnumerator MoveTo(Vector3 destination, CodecraftActionContext context, bool local)
        {
            double start = context.Time;
            Vector3 travel = destination - (local ? transform.localPosition : transform.position);
            Vector3 applied = Vector3.zero;

            while (this && isActiveAndEnabled && context.Time - start < context.Duration)
            {
                float progress = (float)((context.Time - start) / context.Duration);
                Vector3 next = travel * progress;
                ApplyDisplacement(next - applied, local);
                applied = next;
                yield return null;
            }

            if (this && isActiveAndEnabled)
                ApplyDisplacement(travel - applied, local);
        }

        void ApplyDisplacement(Vector3 distance, bool local)
        {
            if (local)
                transform.localPosition += distance;
            else
                transform.position += distance;
        }

        public IEnumerator RotateY(double degrees, CodecraftActionContext context)
        {
            double start = context.Time;
            double applied = 0;
            while (this && isActiveAndEnabled && context.Time - start < context.Duration)
            {
                double next = degrees * (context.Time - start) / context.Duration;
                RotateYImmediate(next - applied);
                applied = next;
                yield return null;
            }

            if (this && isActiveAndEnabled)
                RotateYImmediate(degrees - applied);
        }

        void RotateYImmediate(double degrees) => transform.Rotate(0, (float)degrees, 0, Space.Self);

        public override void ResetState()
        {
            if (useLocalPosition)
                transform.localPosition = initialLocalPosition;
            else
                transform.position = initialWorldPosition;
            transform.localRotation = initialRotation;
        }

        void LateUpdate()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
                return;
            if (EventSystem.current && EventSystem.current.IsPointerOverGameObject())
                return;
            var camera = Camera.main;
            if (camera && Physics.Raycast(camera.ScreenPointToRay(mouse.position.ReadValue()), out var hit) && hit.transform.IsChildOf(transform))
                NotifyClicked();
        }
    }
}
