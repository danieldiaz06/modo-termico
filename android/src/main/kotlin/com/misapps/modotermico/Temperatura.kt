package com.misapps.modotermico

import android.content.Context
import android.content.Intent
import android.content.IntentFilter
import android.os.BatteryManager
import android.os.Build
import android.os.PowerManager

/** Lo que Android deja saber de la temperatura a una app normal. */
class Temperatura(
    /** De 0 (sin límites) a 6 (apagado inminente); null antes de Android 10. */
    val nivel: Int?,
    /** Grados de la batería. */
    val bateria: Float?,
    val ahorro: Boolean,
) {
    val nombre: String
        get() = when (nivel) {
            null -> "Sin datos"
            PowerManager.THERMAL_STATUS_NONE -> "Normal"
            PowerManager.THERMAL_STATUS_LIGHT -> "Templado"
            PowerManager.THERMAL_STATUS_MODERATE -> "Caliente"
            else -> "Muy caliente"
        }

    val explicacion: String
        get() = when (nivel) {
            null -> "Esta versión de Android no informa del estado térmico."
            PowerManager.THERMAL_STATUS_NONE -> "El móvil puede ir a toda velocidad."
            PowerManager.THERMAL_STATUS_LIGHT -> "Empieza a calentarse. Todavía no se nota."
            PowerManager.THERMAL_STATUS_MODERATE -> "El móvil está bajando la velocidad para enfriarse."
            else -> "El móvil va mucho más lento para no dañarse. Déjalo descansar."
        }

    companion object {
        fun leer(c: Context): Temperatura {
            val energia = c.getSystemService(PowerManager::class.java)
            val decimas = c.registerReceiver(null, IntentFilter(Intent.ACTION_BATTERY_CHANGED))
                ?.getIntExtra(BatteryManager.EXTRA_TEMPERATURE, 0) ?: 0
            return Temperatura(
                if (Build.VERSION.SDK_INT >= 29) energia.currentThermalStatus else null,
                if (decimas > 0) decimas / 10f else null,
                energia.isPowerSaveMode,
            )
        }
    }
}
