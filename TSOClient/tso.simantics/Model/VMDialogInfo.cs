using FSO.SimAntics.Primitives;

namespace FSO.SimAntics.Model
{
    public class VMDialogInfo
    {
        public bool Block;
        public VMEntity Caller;
        public VMEntity Icon;
        public uint IconNeighborGUID; //set instead of Icon when the dialog is about a neighbour
        public VMDialogOperand Operand;
        public string Message;
        public string IconName;
        public string Title;

        /// <summary>In TS1, the Sim whose job this is about, for news of someone's work. Null for anything else.</summary>
        public VMAvatar JobSim;

        public string Yes;
        public string No;
        public string Cancel;

        public ulong DialogID; //what primitive this dialog belongs to. (GUID<<32) | (BHAVID<<16) | (pointer) informs ui of duplicates.
    }
}
