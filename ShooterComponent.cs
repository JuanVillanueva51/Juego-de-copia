using Godot;
using System;

public partial class ShooterComponent : Node
{
	/*Metodo de disparo
	Obtiene proyectiles y los arroja.
	Este metodo es asignado a los enemigos que vayana  disparar*/

	[Export] public PackedScene proyectilScene;
	[Export] public Node2D shootPoint;

	[Export] public float projectileSpeed = 300f;
	[Export] public int damage = 1;
	[Export] public float lifeTime = 3f;

	private EnemyBase enemy;
	/*
	Verificamos que sea parte de un enemigo*/
	public override void _Ready()
	{
		enemy = GetParent() as EnemyBase;

		if (enemy == null)
		{
			GD.PrintErr("Igual enemyBase");
		}
	}
	/*
	Hacemos el disparo, este es un disparo simple*/
	public void Shoot()
	{
		if (enemy == null || proyectilScene == null)
			return;

		if (enemy.Player == null)
		{
			GD.PrintErr("Tambien necesitas un enemyBase");
			return;
		}
		/*
		Obtenemos la escena del proyectil como nodo*/
		Node2D proyectil = proyectilScene.Instantiate<Node2D>();
		/*
		Añadimos el proyectil a la escena*/
		GetTree().CurrentScene.AddChild(proyectil);
		/*
		Estos metodos son pare decidir desde donde sale el disparo.
		Sale normalmente desde el enemigo, utiliza
		shootpoint para cambiar eso*/
		if (shootPoint != null)
		{
			proyectil.GlobalPosition = shootPoint.GlobalPosition;
		}
		else
		{
			proyectil.GlobalPosition = enemy.GlobalPosition;
		}
		/*
		Dirigimos el proyectil al jugador*/
		Vector2 direction = proyectil.GlobalPosition.DirectionTo(enemy.Player.GlobalPosition).Normalized();
		proyectil.GlobalRotation = direction.Angle();

		ProjectileMovementComponent movement =
			proyectil.GetNodeOrNull<ProjectileMovementComponent>("ProjectileMovementComponent");
		/*Mandamos el proyectil al proyectilMovementComponent
		asi le decimos hacia donde ir y con que velocidad*/
		if (movement != null)
		{
			movement.SetDirection(direction);
			movement.Speed = projectileSpeed;
		}
		/*
		Componente de daño, le mandamos al proyectilDamageComponent las variables
		que tuilizara para el daño*/
		ProjectileDamageComponent damageComponent =
			proyectil.GetNodeOrNull<ProjectileDamageComponent>("ProjectileDamageComponent");

		if (damageComponent != null)
		{
			damageComponent.Configure(
				damage,
				lifeTime,
				false,
				0,0,0,0,0
			);
		}
	}
	/*
	Mismo metodo de disparo, pero utilizado para eneimgos de varios
	proyectiles.
	Reutiliza la logica de playerShooterComponent y de Shoot()*/
	public void ShootMultipleProjectiles(int projectileQuantity, float spreadDegrees)
{
	if (enemy == null || proyectilScene == null)
		return;
	if (enemy.Player == null)
	{
		GD.PrintErr("enemy base necesario");
		return;
	}
	int quantity = Math.Max(1, projectileQuantity);
	Vector2 spawnPosition;
	if (shootPoint != null)
	{
		spawnPosition = shootPoint.GlobalPosition;
	}
	else
	{
		spawnPosition = enemy.GlobalPosition;
	}
	Vector2 baseDirection = spawnPosition.DirectionTo(enemy.Player.GlobalPosition).Normalized();
	float spreadRadians = Mathf.DegToRad(spreadDegrees);
	float startAngle = -spreadRadians / 2f;
	for (int i = 0; i < quantity; i++)
	{
		float offset = 0f;
		if (quantity > 1)
		{
			float t = (float)i / (quantity - 1);
			offset = startAngle + spreadRadians * t;
		}
		Vector2 direction = baseDirection.Rotated(offset).Normalized();
		Node2D proyectil = proyectilScene.Instantiate<Node2D>();
		GetTree().CurrentScene.AddChild(proyectil);
		proyectil.GlobalPosition = spawnPosition;
		proyectil.GlobalRotation = direction.Angle();
		ProjectileMovementComponent movement =
		proyectil.GetNodeOrNull<ProjectileMovementComponent>("ProjectileMovementComponent");
		if (movement != null)
		{
			movement.SetDirection(direction);
			movement.Speed = projectileSpeed;
		}

		ProjectileDamageComponent damageComponent =
			proyectil.GetNodeOrNull<ProjectileDamageComponent>("ProjectileDamageComponent");

		if (damageComponent != null)
		{
			damageComponent.Configure(
				damage,
				lifeTime,
				false,
				0,0,0,0,0
			);
		}
	}
	}
}
