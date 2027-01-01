using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;

namespace CubyCuby
{
    /// Pago unico de Google Play (Unity IAP 5): un solo producto no consumible que desbloquea el juego completo.
    /// Google es quien manda: al arrancar se le pregunta que ha comprado la cuenta, asi que reinstalar o cambiar de
    /// movil recupera la compra y un reembolso la retira. Sin conexion vale lo ultimo que se supo.
    public class GooglePlayStore : IStore
    {
        /// Mismo identificador que en Play Console > Monetizar > Productos de pago unico.
        public const string ProductId = "full_game";

        private StoreController store;
        private bool buying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() => Checkout.GooglePlay = () => new GooglePlayStore();

        public bool Open => store?.GetProductById(ProductId)?.availableToPurchase == true;
        public string Price => store?.GetProductById(ProductId)?.metadata?.localizedPriceString ?? "";
        public bool UsesKey => false;
        public bool External => false;

        public async void Start()
        {
            store = UnityIAPServices.StoreController();
            // Antes de conectar: una compra que quedo a medias puede llegar en cuanto haya conexion.
            store.OnStoreConnected += () => store.FetchProducts(new List<ProductDefinition> { new ProductDefinition(ProductId, ProductType.NonConsumable) });
            store.OnStoreDisconnected += failure => Debug.LogWarning("[CubyCuby] Google Play no responde: " + failure.Message);
            store.OnProductsFetched += _ => { Checkout.Refresh(); store.FetchPurchases(); };
            store.OnProductsFetchFailed += failure => Debug.LogWarning($"[CubyCuby] Falta el producto «{ProductId}» en Play Console o no esta activo: {failure.FailureReason}");
            store.OnPurchasesFetched += orders => Checkout.SetOwned(orders.ConfirmedOrders.Any(Mine) || orders.PendingOrders.Any(Mine));
            store.OnPurchasesFetchFailed += failure => Debug.LogWarning("[CubyCuby] No se han podido leer las compras: " + failure.Message);
            store.OnPurchasePending += Deliver;
            store.OnPurchaseConfirmed += order => { if (order is FailedOrder failed) Debug.LogWarning("[CubyCuby] Compra sin confirmar; se reintenta al arrancar: " + failed.FailureReason); };
            store.OnPurchaseFailed += Failed;
            store.OnPurchaseDeferred += _ => { buying = false; Checkout.Say("pay.pending"); };
            try { await store.Connect(); }
            catch (Exception error) { Debug.LogWarning("[CubyCuby] Sin tienda: " + error.Message); }
        }

        public void Buy()
        {
            if (buying || !Open) { if (!Open) Checkout.Say("pay.offline"); return; }
            buying = true;
            Checkout.Say("");
            store.PurchaseProduct(store.GetProductById(ProductId));
        }

        public void Restore()
        {
            Checkout.Say(Open ? "pay.checking" : "pay.offline");
            if (!Open) return;
            void Once(Orders orders)
            {
                store.OnPurchasesFetched -= Once;
                Checkout.Say(orders.ConfirmedOrders.Any(Mine) ? "" : "pay.nothing");
            }
            store.OnPurchasesFetched += Once;
            store.FetchPurchases();
        }

        /// Primero se entrega y se guarda; despues se confirma. Si la app se cierra en medio, Google la vuelve a entregar.
        private void Deliver(PendingOrder order)
        {
            buying = false;
            if (!Mine(order)) return;
            Checkout.Say("");
            Checkout.SetOwned(true);
            store.ConfirmPurchase(order);
        }

        private void Failed(FailedOrder order)
        {
            buying = false;
            if (order.FailureReason == PurchaseFailureReason.UserCancelled) { Checkout.Say(""); return; }
            if (order.FailureReason == PurchaseFailureReason.DuplicateTransaction) { store.FetchPurchases(); return; }   // ya era suyo
            Debug.LogWarning("[CubyCuby] Compra fallida: " + order.FailureReason + " " + order.Details);
            Checkout.Say("pay.failed");
        }

        private static bool Mine(Order order) => order.CartOrdered.Items().Any(item => item.Product.definition.id == ProductId);
    }
}
