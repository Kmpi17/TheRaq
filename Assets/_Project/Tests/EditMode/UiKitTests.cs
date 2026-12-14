using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    public class UiKitTests
    {
        [Test]
        public void EveryItem_HasItsIcon()
        {
            foreach (var def in ItemCatalog.All)
                Assert.IsNotNull(UiKit.Icon(UiKit.IconFor(def)), $"{def.Id}: falta el icono «{UiKit.IconFor(def)}»");
        }

        [Test]
        public void EveryTypeface_IsBaked()
        {
            foreach (UiKit.Face face in System.Enum.GetValues(typeof(UiKit.Face)))
            {
                var font = UiKit.Font(face);
                Assert.IsNotNull(font, $"{face}: falta la letra (GTAChiraq > Interfaz > Preparar letras)");
                Assert.IsTrue(font.HasCharacters("áéíóúñÑ¿¡$«»×·"), $"{face}: le faltan signos del español");
            }
        }
    }
}
