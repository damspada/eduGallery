using System;
using UnityEngine;

namespace EduGallery
{
    /// <summary>A simple 3D button. Other scripts subscribe to <see cref="Clicked"/>.</summary>
    public class Clickable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "Press";
        [Tooltip("Sound played when pressed (a file in Resources/Audio/SFX). Empty: no sound.")]
        [SerializeField] private string sound = Sounds.Button;

        public event Action<Clickable> Clicked;

        public string Prompt => Localization.T(prompt);

        public void SetPrompt(string text) => prompt = text;

        public string Sound
        {
            get => sound;
            set => sound = value;
        }

        public void Interact()
        {
            if (!string.IsNullOrEmpty(sound)) GameEvents.RaiseSound(sound, transform.position);
            Clicked?.Invoke(this);
        }
    }
}
