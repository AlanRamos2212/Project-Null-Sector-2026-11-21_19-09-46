using System;
using System.Collections.Generic;
using UnityEngine;

namespace NullSector.Environment
{
    public class ParallaxController : MonoBehaviour
    {
        [Serializable]
        public class ParallaxLayer
        {
            [Tooltip("Nombre identificador de la capa (ej. Skyline, Tuberias, Cables, Suelo, Foreground)")]
            public string layerName;

            [Tooltip("Transform del objeto padre o sprite de esta capa")]
            public Transform layerTransform;

            [Tooltip("Velocidad relativa (0 = fijo al mundo/suelo jugable, 1 = pegado a la camara, <0 = primer plano mas rapido)")]
            [Range(-0.5f, 1f)]
            public float parallaxFactorX;

            [Range(0f, 1f)]
            public float parallaxFactorY = 0.1f;

            [Tooltip("Activar si el sprite se repite infinitamente en horizontal")]
            public bool infiniteHorizontal = true;

            [HideInInspector] public float spriteUnitSizeX;
            [HideInInspector] public Vector3 startPosition;
        }

        [Header("Referencias")]
        [Tooltip("Camara principal que sigue al jugador. Si se deja vacio, toma Camera.main")]
        [SerializeField] private Transform cameraTransform;

        [Header("Configuracion de las 5 Capas")]
        [SerializeField] private List<ParallaxLayer> layers = new List<ParallaxLayer>();

        private Vector3 lastCameraPosition;

        private void Start()
        {
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            if (cameraTransform == null)
            {
                Debug.LogError("[ParallaxController] No se encontro una Camara asignada.");
                enabled = false;
                return;
            }

            lastCameraPosition = cameraTransform.position;

            foreach (var layer in layers)
            {
                if (layer.layerTransform == null) continue;

                layer.startPosition = layer.layerTransform.position;

                if (layer.layerTransform.TryGetComponent<SpriteRenderer>(out var spriteRenderer) && spriteRenderer.sprite != null)
                {
                    layer.spriteUnitSizeX = spriteRenderer.bounds.size.x;
                }
                else
                {
                    layer.infiniteHorizontal = false;
                }
            }
        }

        private void LateUpdate()
        {
            Vector3 deltaMovement = cameraTransform.position - lastCameraPosition;

            foreach (var layer in layers)
            {
                if (layer.layerTransform == null) continue;

                float moveX = deltaMovement.x * layer.parallaxFactorX;
                float moveY = deltaMovement.y * layer.parallaxFactorY;

                layer.layerTransform.position += new Vector3(moveX, moveY, 0f);

                if (layer.infiniteHorizontal && layer.spriteUnitSizeX > 0f)
                {
                    float relativeCameraDistX = cameraTransform.position.x - layer.layerTransform.position.x;

                    if (Mathf.Abs(relativeCameraDistX) >= layer.spriteUnitSizeX)
                    {
                        float offsetPositionX = relativeCameraDistX % layer.spriteUnitSizeX;
                        layer.layerTransform.position = new Vector3(
                            cameraTransform.position.x + offsetPositionX,
                            layer.layerTransform.position.y,
                            layer.layerTransform.position.z
                        );
                    }
                }
            }

            lastCameraPosition = cameraTransform.position;
        }
    }
}
