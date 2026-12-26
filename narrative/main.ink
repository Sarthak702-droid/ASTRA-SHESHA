// ASTRA-SHESHA: The Unrecalled
// Branching Ink narrative graph tracking Dharma, ShaktiAwakened, and AdharmaStrikes.

VAR dharma = 0
VAR shakti_awakened = 0
VAR adharma_strikes = 0
VAR tapasya_bonus = 0
VAR queen_spared = false
VAR rudra_bowed = false
VAR raktabija_cauterized = false
VAR outcast_recalled = false

-> prologue_glass_river

=== prologue_glass_river ===
The river is burning, and there is no wood left to feed it.
The sky over the borderlands of Kalinga hangs copper-red above vitrified black glass.

MAITREYI: "You know that script, Scribe. Your hand is shaking."
SVARAN: (staring at the cracked copper tablet) "It's Agneyastra. First three stanzas. Clean meter."
MAITREYI: "Then turn it off."
SVARAN: "Look at the bottom edge. Someone snapped off the fourth stanza. There's no Samhara—no recall. Whoever gave this king fire didn't want him to win a war. They wanted the sky to remember how to burn."

* [Trace Varunastra to quench the river]
    ~ dharma += 1
    Svaran channels Varuna → Varuna. Rain collapses onto the burning glass, blinding the valley in cool steam.
    -> ch1_flooded_stepwell
* [Read the ink strokes closely first]
    His fingers brush the scorched Tamra-Patra on his forearm. The handwriting matches his own.
    ~ dharma += 1
    -> ch1_flooded_stepwell

=== ch1_flooded_stepwell ===
Chapter 1: The Flooded Stepwell.
Queen Vasuki-Priya shields herself behind Nagastra and a shifting Mahisha-style boon.
Maitreyi leads Svaran to the Viraja Shakti Peetha shrine below the water.
Awakened: Airavata's Ghanta & Varuna's Pasha!
~ shakti_awakened += 2

The queen's chant shatters under the Ghanta's sonic wave, and the Pasha locks her form.

* [Seal her soul into the copper plate (+Tapasya boost)]
    ~ tapasya_bonus += 20
    ~ adharma_strikes += 1
    ~ queen_spared = false
    The plate burns hotter. Maitreyi turns away in silence.
    -> ch2_iron_general
* [Spare her to purify the poisoned stepwell]
    ~ dharma += 2
    ~ queen_spared = true
    The black water clears inch by inch.
    -> ch2_iron_general

=== ch2_iron_general ===
Chapter 2: The Iron General's Last Arrow.
Senapati Rudra stands atop the starving mountain citadel, clutching a single golden feather inscribed with Narayanastra.
Every strike, block, or aggressive dash multiplies the storm of golden arrows: D(r) = D0 * 2^r.
Awakened: Maa Durga's Khetaka!
~ shakti_awakened += 1

* [Sheathe your weapons and bow mid-battle (Press X)]
    ~ dharma += 3
    ~ rudra_bowed = true
    Ten thousand golden shafts lose velocity and dissolve into harmless sparks of light.
    Rudra weeps: "A blind sage smelling of cedar ash gave me the feather."
    -> ch3_crimson_mirror
* [Force through with a Mahastra]
    ~ adharma_strikes += 1
    The sky erupts. You barely escape with scorched sleeves, learning the cost of defiance.
    -> ch3_crimson_mirror

=== ch3_crimson_mirror ===
Chapter 3: The Crimson Mirror.
Kala-Varta proclaims himself Kalki, guarded by a Raktabija blood-curse and the infallible Vaishnavastra.
In the storm-battered Shakti-Peetha sanctum, Svaran awakens Trishula, Khadga, and Agni's Shakti!
~ shakti_awakened += 3

* [Ghanta → Pasha → Khadga → Agni's Shakti (Disrupt Sankalpa)]
    ~ dharma += 2
    ~ raktabija_cauterized = true
    No blood touches the stone. Vaishnavastra fails before its vow completes.
    -> ch4_immortal_outcast
* [Hurl raw elemental Astras at his clones]
    ~ adharma_strikes += 1
    Every strike splits him in two before Maitreyi throws the bronze bell to break the loop.
    -> ch4_immortal_outcast

=== ch4_immortal_outcast ===
Chapter 4: The Immortal Outcast.
On the pale desert of vitrified ash, the Bleeding Outcast begs you to clash Brahmastra against his Brahmashirsha so the gods finally grant him death.
World Stability plummets as the sky fractures.

* [Execute an impossible mid-air Samhara (Press R)]
    ~ dharma += 3
    ~ outcast_recalled = true
    Both Mahastras collapse into quiet starlight. The Outcast kneels—free of the urge to end the world.
    -> ch5_twilight_of_yugas
* [Let the clash shatter the sky]
    ~ adharma_strikes += 2
    Ash storms tear across the horizon before the copper plate forcibly pulls the echoes back.
    -> ch5_twilight_of_yugas

=== ch5_twilight_of_yugas ===
Chapter 5: The Twilight of Yugas.
At the summit of the shattered sun-dial, Acharya Dirghatamas holds Pashupatastra like a dying star.
~ shakti_awakened += 1 // Sudarshana Chakra awakens at the final stand

{ adharma_strikes > 0:
    ACHARYA DIRGHATAMAS: "You proved my point. Even the scribe couldn't resist the fire."
- else:
    ACHARYA DIRGHATAMAS: "Not once did you strike a lesser soul with cosmic fire... impossible."
}

{ adharma_strikes == 0 && shakti_awakened >= 7:
    * [Stand in restraint with all seven Ayudhas (Shunya / Devi's Grace)]
        -> ending_shunya
}
* [Speak the ultimate Maha-Samhara Recall]
    -> ending_maha_samhara
* [Seize Pashupatastra to defeat your Guru]
    -> ending_warden_of_ash

=== ending_shunya ===
ENDING III — THE SHUNYA / DEVI'S GRACE (Secret Ending)
Your restraint itself invalidates Pashupatastra's condition.
The apocalyptic orb dissolves into crimson hibiscus and lotus petals.
For the first time in a century, Acharya Dirghatamas weeps.
-> END

=== ending_maha_samhara ===
ENDING I — MAHA-SAMHARA (True Ending)
Svaran sacrifices his own voice and memory to speak the final Recall.
All Divyastras vanish from the mortal realm, leaving humanity free, fragile, and finally in charge of its own fate.
-> END

=== ending_warden_of_ash ===
ENDING II — THE WARDEN OF ASH (Power Ending)
Svaran seizes Pashupatastra and becomes the immortal jailer of the Astra-Mandala—saving today, while becoming the myth the next age will fear.
-> END
