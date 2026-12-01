namespace Sin.BattleCore
{
    public interface IBattleCommand { string ActorId { get; } long Window { get; } }
    public abstract class BattleCommand : IBattleCommand
    {
        public string ActorId { get; }
        public long Window { get; }
        protected BattleCommand(string actorId,long window) { ActorId=actorId; Window=window; }
    }
    public sealed class MoveCommand : BattleCommand
    {
        public Vec3 Destination { get; }
        public MoveCommand(string actorId,Vec3 destination,long window):base(actorId,window) => Destination=destination;
    }
    public sealed class CastSkillCommand : BattleCommand
    {
        public string SkillId { get; }
        public Vec3 Aim { get; }
        public string TargetId { get; }
        public CastSkillCommand(string actorId,string skillId,Vec3 aim,long window,string targetId=null):base(actorId,window) { SkillId=skillId; Aim=aim; TargetId=targetId; }
    }
    public sealed class EndTurnCommand : BattleCommand
    {
        public EndTurnCommand(string actorId,long window):base(actorId,window) { }
    }
}
