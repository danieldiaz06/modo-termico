package com.misapps.modotermico

import android.app.Activity
import android.content.Context
import android.content.Intent
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.Paint
import android.graphics.drawable.GradientDrawable
import android.os.Bundle
import android.os.Handler
import android.os.Looper
import android.provider.Settings
import android.util.TypedValue
import android.view.Gravity
import android.view.View
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.view.ViewGroup.LayoutParams.WRAP_CONTENT
import android.widget.Button
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.TextView
import kotlin.math.cos
import kotlin.math.min
import kotlin.math.sin

class MainActivity : Activity() {
    private val reloj = Handler(Looper.getMainLooper())
    private lateinit var esfera: Esfera
    private lateinit var estado: TextView
    private lateinit var texto: TextView
    private lateinit var bateria: TextView
    private lateinit var ahorro: TextView

    private val refrescar = object : Runnable {
        override fun run() {
            val t = Temperatura.leer(this@MainActivity)
            esfera.nivel = t.nivel ?: 0
            estado.text = t.nombre
            texto.text = t.explicacion
            bateria.text = "Batería: " + (t.bateria?.let { "%.1f °C".format(it) } ?: "sin datos")
            ahorro.text = if (t.ahorro) "Ahorro de batería: activado" else "Ahorro de batería: desactivado"
            reloj.postDelayed(this, 2000)
        }
    }

    private fun dp(n: Int) = TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_DIP, n.toFloat(), resources.displayMetrics).toInt()

    private fun linea(tamano: Float, color: Int = Color.WHITE) = TextView(this).apply {
        textSize = tamano
        setTextColor(color)
        gravity = Gravity.CENTER
        setPadding(0, dp(4), 0, dp(4))
    }

    override fun onCreate(estadoAnterior: Bundle?) {
        super.onCreate(estadoAnterior)
        val tenue = Color.rgb(0xB0, 0xB4, 0xBA)
        esfera = Esfera(this)
        estado = linea(30f)
        texto = linea(16f, tenue)
        bateria = linea(16f)
        ahorro = linea(16f)
        val boton = Button(this).apply {
            text = "Cambiar el ahorro de batería"
            isAllCaps = false
            textSize = 16f
            setTextColor(Color.WHITE)
            background = GradientDrawable().apply { cornerRadius = dp(24).toFloat(); setColor(Color.rgb(0x3A, 0x3C, 0x42)) }
            setPadding(dp(24), dp(12), dp(24), dp(12))
            setOnClickListener { startActivity(Intent(Settings.ACTION_BATTERY_SAVER_SETTINGS)) }
        }
        val nota = linea(14f, tenue).apply {
            text = "Android no deja que una app cambie el modo térmico del móvil. Lo que más lo enfría es el ahorro de batería. " +
                "Puedes añadir el botón «Modo térmico» a los ajustes rápidos."
        }
        val columna = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            gravity = Gravity.CENTER
            setPadding(dp(28), dp(28), dp(28), dp(28))
            addView(esfera, LinearLayout.LayoutParams(dp(190), dp(190)))
            addView(estado)
            addView(texto)
            addView(View(context), 1, dp(20))
            addView(bateria)
            addView(ahorro)
            addView(View(context), 1, dp(16))
            addView(boton, LinearLayout.LayoutParams(WRAP_CONTENT, WRAP_CONTENT))
            addView(View(context), 1, dp(20))
            addView(nota)
        }
        setContentView(ScrollView(this).apply {
            setBackgroundColor(Color.rgb(0x1E, 0x1F, 0x22))
            isFillViewport = true
            fitsSystemWindows = true
            addView(columna, MATCH_PARENT, WRAP_CONTENT)
        })
    }

    override fun onResume() {
        super.onResume()
        refrescar.run()
        Actualizador.alAbrir(this, "danieldiaz06/modo-termico")
    }

    override fun onPause() {
        super.onPause()
        reloj.removeCallbacks(refrescar)
    }

    override fun onStop() {
        super.onStop()
        Actualizador.alSalir(this)
    }
}

/** El cuentarrevoluciones de los iconos de Windows, con la aguja en el nivel de calor. */
class Esfera(c: Context) : View(c) {
    var nivel = 0
        set(v) { if (field != v) { field = v; invalidate() } }

    private val p = Paint(Paint.ANTI_ALIAS_FLAG).apply { strokeCap = Paint.Cap.ROUND }

    override fun onDraw(l: Canvas) {
        val r = min(width, height) / 2f * 0.94f
        val x = width / 2f
        val y = height / 2f
        p.style = Paint.Style.STROKE
        p.color = Color.WHITE
        p.strokeWidth = r * 0.07f
        l.drawCircle(x, y, r * 0.96f, p)
        p.strokeWidth = r * 0.08f
        p.color = Color.rgb(0x5A, 0x5D, 0x64)
        val a = r * 0.7f
        l.drawArc(x - a, y - a, x + a, y + a, 160f, 220f, false, p)
        // Hasta «grave» (3) la aguja recorre toda la esfera.
        val parte = min(nivel, 3) / 3f
        p.color = when (nivel) { 0 -> Color.rgb(0x5A, 0xA0, 0xFF); 1 -> Color.rgb(0xFF, 0xC8, 0x57); else -> Color.rgb(0xFF, 0x50, 0x50) }
        l.drawArc(x - a, y - a, x + a, y + a, 160f, 30f + 190f * parte, false, p)
        val angulo = Math.toRadians(190.0 + 190.0 * parte)
        p.color = Color.WHITE
        l.drawLine(x + cos(angulo).toFloat() * r * 0.18f, y + sin(angulo).toFloat() * r * 0.18f, x + cos(angulo).toFloat() * r * 0.5f, y + sin(angulo).toFloat() * r * 0.5f, p)
        l.drawCircle(x, y, r * 0.16f, p)
    }
}
