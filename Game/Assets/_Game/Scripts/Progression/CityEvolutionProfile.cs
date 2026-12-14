using System;
using System.Linq;
using Game.Combat;
using Game.Contracts;
using Game.Core;

namespace Game.Progression
{
    public sealed partial class CityProgressionSession
    {
        private static string Token(CityFamily family,string part)=>"evo/"+family+"/"+part;
        private static bool Valid(CityFamily id)=>(uint)id<9;
        internal static bool ValidEvolution(string[] ids)
        {
            foreach(string id in ids)
            {
                if(!id.StartsWith("evo/",StringComparison.Ordinal))continue;
                var path=id.Split('/');
                if(path.Length!=3 || !Enum.TryParse<CityFamily>(path[1],out var f) || !Valid(f) || path[1]!=f.ToString())return false;
                string tag=path[2];
                if(tag=="seen")continue;
                if(tag=="II")continue;
                if(tag!="A" && tag!="B" && tag!="useA" && tag!="useB")return false;
                if(!ids.Contains(Token(f,"II")))return false;
                if(tag.StartsWith("use") && !ids.Contains(Token(f,tag.Substring(3))))return false;
                if(ids.Contains(Token(f,"useA"))==ids.Contains(Token(f,"useB")))return false;
            }
            return true;
        }

        internal int Components=>profile?.components??0;
        internal bool Known(CityFamily f)=>Valid(f) && (f is CityFamily.Knife or CityFamily.Pistol || Has(f,"seen") || Has(f,"II"));
        private bool Has(CityFamily f,string tag)=>profile?.unlockedIds.Contains(Token(f,tag))==true;
        internal bool Owns(CityFamily f,CityTier tier)=>tier==CityTier.I || Has(f,tier.ToString());
        internal CityTier Level(CityFamily f)=>Has(f,"useA")?CityTier.A:Has(f,"useB")?CityTier.B:Has(f,"II")?CityTier.II:CityTier.I;
        internal static int Price(CityTier tier)=>tier==CityTier.II?60:120;
        internal static int Parts(CityTier tier)=>tier==CityTier.II?3:5;
        private static bool CreditParts(ProfileData next,int count)
        {
            if(count<0 || next.components>int.MaxValue-count)return false;
            next.components+=count;
            return true;
        }

        internal bool Discover(string id,CityFamily f)
        {
            if(!Valid(f) || run==null || run.Id!=id || run.Route!=CityEconomy.FullRoute)return false;
            if(Known(f))return true;
            var next=profile.Copy();
            next.unlockedIds=next.unlockedIds.Append(Token(f,"seen")).ToArray();
            return CommitProfile(next).Status==ProgressionStatus.Applied;
        }

        internal ProgressionResult Develop(ProgressionCommandKey key,CityFamily family,CityTier tier,bool select=false)
        {
            string token=Token(family,tier.ToString());
            return Execute(key,nameof(Develop),token+(select?"/select":"/buy"),()=>
            {
                var error=EnsureWritableProfile();
                if(error.HasValue)return error.Value;
                if(run!=null || profile.activeRun.Exists)return Reject(ProgressionFailure.WrongPhase);
                if(!Known(family) || tier is not (CityTier.II or CityTier.A or CityTier.B))
                    return Reject(ProgressionFailure.UnknownTarget);
                foreach(var receipt in profile.homePurchases)
                    if(receipt.actionId==key.ActionId)return !select && receipt.offerId==token?Replayed:Reject(ProgressionFailure.Conflict);
                if(tier!=CityTier.II && !Owns(family,CityTier.II))return Reject(ProgressionFailure.RegionLocked);
                var next=profile.Copy();
                if(select)
                {
                    if(tier==CityTier.II || !Owns(family,tier))return Reject(ProgressionFailure.UnknownTarget);
                    if(Level(family)==tier)return Replayed;
                }
                else
                {
                    if(Owns(family,tier))return Reject(ProgressionFailure.AlreadyPurchased);
                    if(next.components<Parts(tier))return Reject(ProgressionFailure.InsufficientComponents);
                    if(next.confirmedCrystals<Price(tier))return Reject(ProgressionFailure.InsufficientCrystals);
                    next.components-=Parts(tier);
                    next.confirmedCrystals-=Price(tier);
                    next.unlockedIds=next.unlockedIds.Append(token).ToArray();
                    next.homePurchases=next.homePurchases.Append(new HomePurchaseReceipt{actionId=key.ActionId,offerId=token}).ToArray();
                }
                if(select || tier!=CityTier.II && Level(family)==CityTier.II)
                    next.unlockedIds=next.unlockedIds.Where(x=>x!=Token(family,"useA") && x!=Token(family,"useB"))
                        .Append(Token(family,"use"+tier)).ToArray();
                return CommitProfile(next);
            },home:true);
        }

        internal ProgressionResult SewerParts(string cityId)
        {
            string token="parts/sewer/"+cityId;
            return Execute(new ProgressionCommandKey(cityId,"sewer-parts"),nameof(SewerParts),cityId,()=>
            {
                var error=EnsureWritableProfile();
                if(error.HasValue)return error.Value;
                if(run!=null || profile.activeRun.Exists ||
                    !profile.finishedRuns.Any(receipt=>receipt.runId==cityId && receipt.outcome==RunOutcome.Victory))
                    return Reject(ProgressionFailure.WrongPhase);
                if(profile.unlockedIds.Contains(token))return Replayed;
                var next=profile.Copy();
                if(!CreditParts(next,2))return Reject(ProgressionFailure.ResourceFull);
                next.unlockedIds=next.unlockedIds.Append(token).ToArray();
                return CommitProfile(next);
            });
        }
    }
}
