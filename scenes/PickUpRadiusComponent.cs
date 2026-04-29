using Godot;
using System;

public partial class PickupRadiusComponent : Area2D
{
	/*
	Meetodo del Area2D de pickUP del jugador
	Lo utilizamos para recolectar
	No hace falta cambiar nada*/
	private Node player;
	public override void _Ready()
	{
		player = GetParent();
		if (player == null || !player.IsInGroup("player"))
		{
			GD.PrintErr("player porfavor raius");
		}
		AreaEntered += OnAreaEntered;
	}
	private void OnAreaEntered(Area2D area)
	{
		if (area is not BasePick pickup)
			return;
		pickup.Collect(player);
	}
}
