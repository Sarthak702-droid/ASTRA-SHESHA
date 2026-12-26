# World Rules & Mythological Laws

Every mechanic in **ASTRA-SHESHA** enforces an authentic scriptural rule:

1. **The Law of Samhara (Recall):**
   - Invoking a Divyastra without its fourth stanza (*Samhara*) leaves the energy permanently active in the mortal realm.
   - Pressing **`R`** dispatches a `RecallCommand` across the Event Bus to cancel active Mahastras mid-flight.
2. **The Narayanastra Escalation Law:**
   - While *Narayanastra* is active, attacking, blocking, or aggressive dashing increments resistance $r$ and scales damage exponentially: $D(r) = D_0 \cdot 2^r$.
   - Pressing **`X` (Sheathe & Bow)** transitions Svaran's HSM to `State.Surrender`, sets hostility to `0`, and damps arrow velocity via $v(t) = v_0 e^{-\lambda t}$.
3. **The Shakti-Peetha Failsafe:**
   - Ancient *Vardaan* (boons) make certain keepers immune to Tier 1 and Tier 3 Astras.
   - Only **Maa Durga's Shakti Ayudhas** (Tier 2) break these rules (e.g., *Ghanta* interrupts chanting, *Pasha* locks shapeshifting, *Khadga* + *Agni-Shakti* halt *Raktabija* cloning).
4. **The Raktabija Blood-Curse Law:**
   - Hitting a *Raktabija Echo* with standard elemental or cosmic Astras spawns **two stronger clones** per strike.
   - Required sequence: **Ghanta** (silence chant) -> **Pasha** (bind form) -> **Khadga** (time-sliced sever) -> **Agni's Shakti** (cauterize).
5. **World Stability ($S \in [0, 100]$):**
   - When two Mahastras collide, stability drops by $\Delta S = -k \cdot (P_1 \cdot P_2)$.
   - If $S \to 0$, *Loka-Kshaya* (arena collapse) occurs unless **`R` (Samhara)** is executed during the clash window.
6. **The Dharma / Shunya Secret Law:**
   - Firing any Tier 3 Mahastra against a weaker enemy increments `AdharmaStrikes`.
   - Unlocking **The Shunya / Devi's Grace (Secret Ending)** requires `AdharmaStrikes == 0` and all 7 of Maa Durga's Ayudhas awakened.
