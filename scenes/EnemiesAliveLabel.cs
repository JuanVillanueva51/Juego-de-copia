using Godot;
using System;

public partial class EnemiesAliveLabel : Label
{
	private WaveManager waveManager;
	/*
	Label dentro de la escena de game
	Solo le mandamos el waveManager para obtener los enemigos vivos y 
	actualizamos el valor constantemente*/
	public override void _Ready()
	{
		waveManager = GetTree().GetFirstNodeInGroup("wave_manager") as WaveManager;

		if (waveManager == null)
		{
			GD.PrintErr("Dame un waveManager desgraciado label");
		}
	}

	public override void _Process(double delta)
	{
		if (waveManager == null)
			return;

		Text = "Enemigos vivos: " + waveManager.EnemigosVivos;
	}
}
