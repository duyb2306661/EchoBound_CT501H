public static class SpriteFacingPolicy
{
    public static bool ShouldFlip(bool facingRight, bool sourceFacesRight)
    {
        return facingRight != sourceFacesRight;
    }
}
