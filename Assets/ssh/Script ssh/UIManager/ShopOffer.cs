// 상점 상품 하나
public class ShopOffer
{
    public enum OfferType
    {
        UnlockSkill,  // 새 기술
        ReduceCommand // 익힌 기술의 커맨드 단축
    }

    public OfferType type;
    public Skill skill; // 단축 상품이면 줄일 대상
    public int cost;

    public string Title => type == OfferType.UnlockSkill ? skill.Label : $"{skill.Label} 단축";

    public static ShopOffer Unlock(Skill skill)
    {
        return new ShopOffer { type = OfferType.UnlockSkill, skill = skill, cost = skill.skillCost };
    }

    public static ShopOffer Reduce(Skill skill, int cost)
    {
        return new ShopOffer { type = OfferType.ReduceCommand, skill = skill, cost = cost };
    }
}
