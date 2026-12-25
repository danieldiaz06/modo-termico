package com.misapps.modotermico

import android.annotation.SuppressLint
import android.app.PendingIntent
import android.content.Intent
import android.os.Build
import android.service.quicksettings.Tile
import android.service.quicksettings.TileService

/** Botón de los ajustes rápidos: enseña el estado y abre la app. */
class Azulejo : TileService() {
    override fun onStartListening() {
        val t = Temperatura.leer(this)
        val boton = qsTile ?: return
        val grados = t.bateria?.let { "%.0f °C".format(it) }
        boton.state = if ((t.nivel ?: 0) > 0) Tile.STATE_ACTIVE else Tile.STATE_INACTIVE
        boton.label = t.nombre
        if (Build.VERSION.SDK_INT >= 29) boton.subtitle = grados ?: "Modo térmico"
        boton.updateTile()
    }

    @SuppressLint("StartActivityAndCollapseDeprecated")
    override fun onClick() {
        val abrir = Intent(this, MainActivity::class.java).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
        if (Build.VERSION.SDK_INT >= 34) {
            startActivityAndCollapse(PendingIntent.getActivity(this, 0, abrir, PendingIntent.FLAG_IMMUTABLE))
        } else {
            @Suppress("DEPRECATION")
            startActivityAndCollapse(abrir)
        }
    }
}
