namespace RitimOyunu.Sim
{
    /// <summary>
    /// Oyuncunun ölçülmüş gecikmeleri (saniye). İki ayrı ölçümdür, birbirine karıştırılmamalıdır:
    ///
    /// HeardOffset: SESE göre basınca çıkan sapma = kulaklık gecikmesi + tuş gecikmesi + kişisel alışkanlık.
    /// SeenOffset : GÖRÜNTÜYE göre basınca çıkan sapma = ekran gecikmesi + tuş gecikmesi + kişisel alışkanlık.
    ///
    /// Tek başına hiçbiri "kulaklık gecikmesi" değildir. Ama farkları alınınca tuş payı gider ve
    /// "ses, görüntüden ne kadar geç ulaşıyor" kalır; görüntüyü sese oturtmak için gereken de budur.
    /// </summary>
    public readonly struct LatencyProfile
    {
        public readonly double HeardOffset;
        public readonly double SeenOffset;

        public LatencyProfile(double heardOffset, double seenOffset)
        {
            HeardOffset = heardOffset;
            SeenOffset = seenOffset;
        }

        /// <summary>Basışı değerlendirirken kullanılacak zaman: oyuncunun duyduğu müziğe göre.</summary>
        public double JudgeTime(double tapSongTime) => tapSongTime - HeardOffset;

        /// <summary>Görüntüyü çizerken kullanılacak zaman: ekrandaki vuruş kulaktakiyle çakışsın.</summary>
        public double VisualTime(double songTime) => songTime - (HeardOffset - SeenOffset);
    }
}
