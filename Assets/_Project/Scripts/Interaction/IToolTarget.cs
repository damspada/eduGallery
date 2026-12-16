namespace EduGallery
{
    /// <summary>
    /// Something a held object can be used on, for example a paint pot for the brush.
    /// On desktop the player points at it and clicks; in VR the hand simply touches it.
    /// </summary>
    public interface IToolTarget
    {
        /// <summary>Text shown to the player, or null if this tool cannot be used here.</summary>
        string PromptFor(Grabbable tool);

        void UseTool(Grabbable tool);
    }
}
