using Godot;
using System;

public partial class Necromancer : EnemyBase
{
	private AnimatedSprite2D sprite;
	private EnemyAnimatedAttackComponent attackComponent;
		/*Este metodo sera igual en todos los enemigos por lo que se incluira el mismo mensaje
	No es necesario cambiar nada del metodo*/
	
	/*
	Lo que hacemos es obtener los valores dentro de enemyBase, que modificaremos
	en el inspector de el nodo de ESTE ENEMIGO. y lo añadiremos al grupo de enemigos
	Lo siguiente son comprobaciones para saber si esta dentro de una animacion de ataque
	de tal manera de que la animacion de walk no se este sobreponiendo a la animacion
	de ataque*/
	public override void _Ready()
	{
		AddToGroup("enemy");
		base._Ready();

		sprite = GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");

		foreach (Node child in GetChildren())
		{
			if (child is EnemyAnimatedAttackComponent component)
			{
				attackComponent = component;
				break;
			}
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (attackComponent != null && attackComponent.IsAttacking)
			return;

		UpdateAnimation();
	}

	private void UpdateAnimation()
	{
		if (sprite == null)
			return;

		if (Velocity.Length() > 0.1f)
		{
			if (Velocity.X > 0.2f)
				sprite.FlipH = true;
			else if (Velocity.X < -0.2f)
				sprite.FlipH = false;

			PlayAnim("walk");
		}
		else
		{
			PlayAnim("walk");
		}
	}

	private void PlayAnim(string anim)
	{
		if (sprite.Animation != anim)
			sprite.Play(anim);
	}
}
