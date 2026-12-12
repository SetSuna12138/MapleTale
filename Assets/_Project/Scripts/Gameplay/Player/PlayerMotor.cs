using System;
using System.Collections;
using UnityEngine;

namespace Game.Gameplay.Player
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputReader))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float _moveSpeed = 6f;
        [SerializeField] private float _sprintMultiplier = 1.5f;
        [SerializeField] private float _acceleration = 30f;
        [SerializeField] private float _rotationSpeed = 720f;

        [Header("Jumping")]
        [SerializeField] private float _jumpHeight = 1.2f;
        [SerializeField] private float _gravity = -25f;
        [SerializeField] private float _coyoteTime = 0.1f;

        [Header("References")]
        [SerializeField] private Transform _cameraTransform;

        private CharacterController _controller;
        private PlayerInputReader _input;
        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _coyoteTimer;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<PlayerInputReader>();
        }

        private void Update()
        {
            var moveDirection = GetCameraRelativeDirection(_input.Move);
            var speed = _moveSpeed * (_input.SprintHeld ? _sprintMultiplier : 1f);

            _horizontalVelocity = Vector3.MoveTowards(
                _horizontalVelocity,
                moveDirection * speed,
                _acceleration * Time.deltaTime);

            UpdateGravityAndJump();

            _controller.Move((_horizontalVelocity + Vector3.up *_verticalVelocity) * Time.deltaTime);

            RotateTowards(moveDirection);
        }

        private Vector3 GetCameraRelativeDirection(Vector2 input)
        {
            if(_cameraTransform == null)
            {
                return new Vector3(input.x, 0f, input.y);
            }

            var forward = _cameraTransform.forward;
            forward.y = 0f;
            forward.Normalize();

            var right = _cameraTransform.right;
            right.y = 0f;
            right.Normalize();

            var direction = forward * input.y + right * input.x;
            return direction.sqrMagnitude > 1f ? direction.normalized : direction;
        }

        private void UpdateGravityAndJump()
        {
            if (_controller.isGrounded)
            {
                _coyoteTimer = _coyoteTime;

                // 贴地时保持一个向下的速度，避免 CharacterController 在斜坡上抖动。
                if (_verticalVelocity < 0f)
                {
                    _verticalVelocity = -2f;
                }
            }
            else
            {
                _coyoteTimer -= Time.deltaTime;
            }

            if (_input.JumpPressedThisFrame && _coyoteTimer > 0f)
            {
                _verticalVelocity = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
                _coyoteTimer = 0f;
            }

            _verticalVelocity += _gravity * Time.deltaTime;
        }

        private void RotateTowards(Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.001f)
            {
                return;
            }

            var targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                _rotationSpeed * Time.deltaTime);
        }
    }
}