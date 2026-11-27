namespace TheStockKeeper.Domain.Common;

public interface IReconstitutable<TSelf, TStored>
    where TSelf : IReconstitutable<TSelf, TStored>
{
    static abstract TSelf FromStorage(TStored stored);
}
