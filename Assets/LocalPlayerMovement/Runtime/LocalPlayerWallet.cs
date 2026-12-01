using UnityEngine;
namespace StealRoblox.Movement
{
    [DisallowMultipleComponent]
    public sealed class LocalPlayerWallet : MonoBehaviour
    {
        [SerializeField] private long balance;
        public long Balance => balance;
        public event System.Action Changed;
        public bool TrySpendCurrency(int amount)
        {
            if (amount < 0 || balance < amount) return false;
            if (amount == 0) return true;
            balance -= amount;
            Changed?.Invoke();
            return true;
        }
        public void AddCurrency(int amount)
        {
            if (amount <= 0) return;
            balance += amount;
            Changed?.Invoke();
        }
    }
}
