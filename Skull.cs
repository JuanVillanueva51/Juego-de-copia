using Godot;
using System;

public partial class Skull : EnemyBase
{
	private AnimatedSprite2D sprite;

	public override void _Ready()
	{
		AddToGroup("enemy");
		base._Ready();

		sprite = GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
	}

	public override void _PhysicsProcess(double delta)
	{
		if (sprite == null)
			return;

		if (Velocity.Length() > 0.1f)
		{
			if (sprite.Animation != "walk")
				sprite.Play("walk");
		}
	}
}
