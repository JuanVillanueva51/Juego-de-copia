using Godot;
using System;
using System.Collections.Generic;

/*
Enum para decir que tipo de ataque hara el enemigo*/
public enum EnemyAttackType
{
	Melee,
	Ranged,
	MultipleRangedEnemy,
	Summon
}

public partial class EnemyAnimatedAttackComponent : Node
{
	/*
	Le damos el tipo de ataque*/
	[Export] public EnemyAttackType attackType = EnemyAttackType.Melee;
	/*
	Le damos el sprite, animationplayer y su rango de ataque*/
	[Export] public AnimatedSprite2D animatedSprite;
	[Export] public AnimationPlayer animationPlayer;
	[Export] public Area2D attackRange;

	/*
	Esto se usa exclusivamente por enemigos melees.
	Corresponde a el hitbox y su area*/
	[Export] public Area2D hitbox;
	[Export] public CollisionShape2D hitboxDamageShape;
	[Export] public int damage = 1;

	/*
	Utilizados por enemigos ranged y multpleRanged
	le damos un shooterComponent, en caso de multiple ranged le
	damos tambien cantidad de proyectiles y dispersion*/
	[Export] public ShooterComponent shooterComponent;
	[Export] public int projectileQuantity = 3;
	[Export] public float projectileSpread = 30f;

	/*
	Exclusivo para summon
	Le damos la escena del summon que invocara
	junto con un point y offset para decidir hacia donde se spawneara el 
	summon
	y una cantidad maxima de summons*/
	[Export] public PackedScene summonScene;
	[Export] public Node2D summonPoint;
	[Export] public Vector2 summonOffset = new Vector2(0, -32);
	[Export] public int maxSummonsAlive = 3;
	[Export] public WaveManager waveManager;
	/*
	Este lo utilizan todos, es lo mismo que decir velocidada a la que hara su 
	ataque*/
	[Export] public float cooldown = 1.5f;
	/*
	Nombres de animaciones
	No cambiar dado que no se tienen mas animaciones*/
	[Export] public string attackName = "attack";
	[Export] public string idleName = "walk";
	[Export] public string walkName = "walk";

	[Export] public bool flipAttack = true;

	private Node2D player;
	private Node2D enemy;
	/*
	Para saber si esta en rango y si el enemigo esta atacando
	junto con timer para decidir cuando puede atacar*/
	private bool inRange = false;
	private bool isAttacking = false;
	private float timer = 0f;
	/*
	La hitbox original es no funcional
	summonsAlive determina cuandos summons tiene el summoner
	en el juego. Asi no aparecen mas de el maximo*/
	private float originalHitboxX;
	private int summonsAlive = 0;
	/*
	Este se usa para que al atacar no golpee al jugador mas de 1 vez*/
	private HashSet<Node> hitBodies = new HashSet<Node>();
	/*
	Para utilizarlo dentro de los enemigos y que no se sobrelape
	la animacion de caminar con la animacion de ataque*/
	public bool IsAttacking => isAttacking;
	
	public override void _Ready()
	{
		/*
		Agarramos al player dentro del game y al enemigo
		como parent del nodo de EnemyAnimatedAttackComponent*/
		player = GetTree().GetFirstNodeInGroup("player") as Node2D;
		enemy = GetParent<Node2D>();
		if (enemy == null)
		{
			GD.Print("Enemigo no encontrado en EnemyAnimatedAttackComponent");
			return;
		}
		if (player == null)
		{
			GD.PrintErr("Player innexistente dentro de EnemyAnimatedAttackComponent");
		}
		/*
		Obtenemos el waveManager del game en caso de que no lo tengamos ya*/
		if (waveManager == null)
		{
			waveManager = GetTree().GetFirstNodeInGroup("wave_manager") as WaveManager;
		}
		/*
		Verificamos que exista un attack range y 
		inicializamos sus atributos*/
		if (attackRange != null)
		{
			/*
			Monitoreamos para estar checando si se entra
			dentro del radio*/
			attackRange.Monitoring = true;
			//Actualmente solo AreaEntered funciona
			attackRange.BodyEntered += OnBodyEntered;
			attackRange.BodyExited += OnBodyExited;

			attackRange.AreaEntered += OnAreaEntered;
			attackRange.AreaExited += OnAreaExited;
		}
		else
		{
			GD.PrintErr("Debe ser parte de un attackRange");
		}
		/*
		Asignamos el metodo de onAnimaitonFinished al
		finalizar la animacion dentro del animationPlayer*/
		if (animationPlayer != null)
		{
			animationPlayer.AnimationFinished += OnAnimationFinished;
		}
		else
		{
			GD.PrintErr("No existe animationPlayer dentro de EnemyAnimatedAttackComponent");
		}
		/*
		Justo como en el range, pero esta vez para el melee
		Ya que se utiliza hitbox, inicializaremos la hitbox en caso de que
		el tipo de ataque sea melee*/
		if (attackType == EnemyAttackType.Melee)
		{
			SetupMelee();
		}
	}

	private void SetupMelee()
	{
		if (hitbox == null)
		{
			GD.PrintErr("No hay hitbox asignada a EnemyAnimatedAttackComponent");
			return;
		}

		if (hitboxDamageShape == null)
		{
			GD.PrintErr("No hay shape asignada al hitbox");
			return;
		}
		/*
		Como se vio antes
		Aqui se inicalizan los atributos de la hitbox
		El monitoreo se hace falso porque no queremos que este
		revisando si el jugador existe hasta que vaya a golpearlo
		lo mismo con la shape*/
		hitbox.Monitoring = false;
		hitbox.BodyEntered += OnMeleeBodyEntered;
		hitbox.AreaEntered += OnMeleeAreaEntered;
		hitboxDamageShape.Disabled = true;
		/*
		No es funcional, pero esto era para guardar la posicion de la
		hitbox original en caso de que la vayamos a voltear*/
		originalHitboxX = Mathf.Abs(hitbox.Position.X);
	}
	public override void _Process(double delta)
	{
		/*
		Este se llama constantemente para saber si el jugador
		esta dentro del rango*/
		UpdateRangeState();
		/*
		Vamos reduciendo el tiempo del timer para que pueda atacar
		esto solo se hace si es mayor a 0*/
		if (timer > 0f)
		{
			timer -= (float)delta;
		}
		/*
		Si la funcion retorno verdadero, iniciamos el ataque*/
		if (CanStartAttack())
		{
			StartAttack();
		}
	}
	/*
	Checa para validar si puede atacar
	para ello el jugador debe estar en rango, el enemigo
	debe no estar atacando
	el temporizador debe ser menor o igual a 0
	y debe poder summonear enemigos*/
	private bool CanStartAttack()
	{
		if (!inRange)
			return false;

		if (isAttacking)
			return false;

		if (timer > 0f)
			return false;

		if (attackType == EnemyAttackType.Summon && summonsAlive >= maxSummonsAlive)
			return false;

		return true;
	}
	/*
	Aqui validamos si se encuentra al jugador enel rango*/
	private void UpdateRangeState()
	{
		if (attackRange == null)
			return;
		bool foundPlayer = false;
		/*
		Originalmente esto debia ser suficiente, pero no se 
		encontro al jugador con el body*/
		foreach (Node2D body in attackRange.GetOverlappingBodies())
		{
			if (IsPlayer(body))
			{
				foundPlayer = true;
				player = GetPlayerNode(body);
				break;
			}
		}
		if (!foundPlayer)
		{
			/*
			Asi que se cambio a esto, buscamos por area*/
			foreach (Area2D area in attackRange.GetOverlappingAreas())
			{
				if (IsPlayer(area))
				{
					foundPlayer = true;
					player = GetPlayerNode(area);
					break;
				}
			}
		}
		/*
		En caso de encontrase decimos que se encontro al jugador asignando
		true al foundPlayer*/
		inRange = foundPlayer;
	}
	/*
	Puede ataccar*/
	private void StartAttack()
	{
		if (animationPlayer == null)
			return;
		/*
		Inicializamos los valores, volviendo el temporizador al cooldown del ataque
		decimos que puede atacar
		y limpiamos el hitBodies.*/
		isAttacking = true;
		timer = cooldown;
		hitBodies.Clear();
		//No funciona
		if (flipAttack)
		{
			LookAtPlayer();
		}
		/*
		Para hacer el ataque, una validacion porque no estaba atacando*/
		if (animatedSprite != null)
		{
			animatedSprite.Play(attackName);
		}

		animationPlayer.Play(attackName);
	}

	/*
	Componente de los ataques melee*/
	public void StartAttackHitbox()
	{
		/*
		Validamos que sea un ataque de un enemigo tipo melee
		y que isAttacking sea true*/
		if (!isAttacking)
			return;

		if (attackType != EnemyAttackType.Melee)
			return;
		/*
		Limpiamos el hitBodiex.
		Esto para que se pueda golpear al jugador, pero no mas de una vez*/
		hitBodies.Clear();
		/*
		Activamos las hitbox y el daño de la hitbox*/
		if (hitbox != null)
		{
			hitbox.SetDeferred("monitoring", true);
		}

		if (hitboxDamageShape != null)
		{
			hitboxDamageShape.SetDeferred("disabled", false);
		}
	}

	/*
	Similar al final de la anterior, pero desactivamos la hitbox*/
	public void StopAttackHitbox()
	{
		if (hitbox != null)
		{
			hitbox.SetDeferred("monitoring", false);
		}

		if (hitboxDamageShape != null)
		{
			hitboxDamageShape.SetDeferred("disabled", true);
		}
	}

	/*
	Metodo global para los enemigos que no son melees*/
	public void ExecuteAttackAction()
	{
		/*
		Comprobamos que se este acando*/
		if (!isAttacking)
			return;
		/*Entramos a un case diferente dependiendo del tipo de ataque*/
		switch (attackType)
		{
			/*Cada tipo de ataque tiene su metodo 
			que llama dentro del executeaAction
			NOTA: al hacer una nueva animacion, para activar el ataque
			dentro de las funiones de animationPlayer ocupas
			llamar executeAttackAction*/
			case EnemyAttackType.Ranged:
				ExecuteRangedAttack();
				break;

			case EnemyAttackType.MultipleRangedEnemy:
				ExecuteMultipleRangedAttack();
				break;

			case EnemyAttackType.Summon:
				ExecuteSummonAttack();
				break;

			case EnemyAttackType.Melee:
				break;
		}
	}
	/*
	Vericiamos que no haya errores con los componentes y eejcutamos
	shoot dentro de shooterComponent*/
	private void ExecuteRangedAttack()
	{
		if (shooterComponent == null)
		{
			GD.PrintErr("Necesita shooter component EnemyAnimatedAttackComponent");
			return;
		}

		shooterComponent.Shoot();
	}
	/*Mismo que el anterior, pero para enemigos de multiples proyectiles*/
	private void ExecuteMultipleRangedAttack()
	{
		if (shooterComponent == null)
		{
			GD.PrintErr("Necesita shooter component EnemyAnimatedAttackComponent");
			return;
		}

		shooterComponent.ShootMultipleProjectiles(projectileQuantity, projectileSpread);
	}

	private void ExecuteSummonAttack()
	{
		if (summonScene == null)
		{
			GD.PrintErr("Necesita tener un summonScene");
			return;
		}
		/*
		Verificamos que tenga disponibles summons para invocar*/
		if (summonsAlive >= maxSummonsAlive)
			return;
		/*
		Agarramos la escena del summonco un nodo*/
		Node summonNode = summonScene.Instantiate();
		/*Necesita ser un nodo2D*/
		if (summonNode is not Node2D summon)
		{
			summonNode.QueueFree();
			return;
		}
		/*Creamos el hijo en la scena*/
		GetTree().CurrentScene.AddChild(summon);
		/*Lo invocamos en el summonPoint*/
		if (summonPoint != null)
		{
			summon.GlobalPosition = summonPoint.GlobalPosition;
		}
		/*Si no existe, simplemente le damos la posicion del enemigo y
		lo ponemos un poco fuera*/
		else
		{
			summon.GlobalPosition = enemy.GlobalPosition + summonOffset;
		}
		/*
		Esta era logica antigua del waveManager*/
		summon.AddToGroup("enemy");
		/*Añadimos al grupo de enemigos, lo añadimos al contador de vivos
		y si sale del arbol contamos que murio*/
		summonsAlive++;

		summon.TreeExited += () =>
		{
			summonsAlive--;
		};
		/*
		Este es el mero mole. Aqui entra a invocar el summon pero dentro
		de la oleada*/
		if (waveManager != null)
		{
			waveManager.RegisterEnemy(summon);
		}
		else
		{
			GD.PrintErr("Usted necesita un waveManager");
		}
	}
		/*Si acabo de atacar se apaga todo
		Este se llama dentro del animationPlayer*/
	public void FinishAttack()
	{
		if (!isAttacking)
			return;

		if (attackType == EnemyAttackType.Melee)
		{
			StopAttackHitbox();
		}

		isAttacking = false;

		if (animatedSprite != null)
		{
			if (inRange)
			{
				animatedSprite.Play(idleName);
			}
			else
			{
				animatedSprite.Play(walkName);
			}
		}
	}
	/*
	Este se invoca como vimos al inicio dandose al 
	animationPlayer.Finished*/
	private void OnAnimationFinished(StringName animationName)
	{
		if (animationName.ToString() == attackName)
		{
			FinishAttack();
		}
	}
	/*No funcional*/
	private void OnBodyEntered(Node2D body)
	{
		if (!IsPlayer(body))
			return;

		inRange = true;
		player = GetPlayerNode(body);
	}
	/*No funcional*/
	private void OnBodyExited(Node2D body)
	{
		if (!IsPlayer(body))
			return;

		inRange = false;
	}
	/*Si funcional*/
	private void OnAreaEntered(Area2D area)
	{
		if (!IsPlayer(area))
			return;

		inRange = true;
		player = GetPlayerNode(area);
	}
	/*Si funcional*/
	private void OnAreaExited(Area2D area)
	{
		if (!IsPlayer(area))
			return;

		inRange = false;
	}
	/*No funcional*/
	private void OnMeleeBodyEntered(Node2D body)
	{
		TryMeleeDamage(body);
	}
	/*Funcional, si esta en el area de melee, hace daño*/
	private void OnMeleeAreaEntered(Area2D area)
	{
		TryMeleeDamage(area);
	}
	/*
	Busca si esta,
	hace el daño*/
	private void TryMeleeDamage(Node node)
	{
		if (!isAttacking)
			return;

		if (attackType != EnemyAttackType.Melee)
			return;

		if (!IsPlayer(node))
			return;

		Node2D playerNode = GetPlayerNode(node);

		if (playerNode == null)
			return;

		if (hitBodies.Contains(playerNode))
			return;

		var health = playerNode.GetNodeOrNull<HealthComponent>("HealthComponent");

		if (health == null)
		{
			GD.PrintErr("No hay healthcomponent en: " + playerNode.Name);
			return;
		}

		hitBodies.Add(playerNode);
		health.takeDamage(damage);
	}
	/*Encuentra el player.
	Dios sepa como*/
	private bool IsPlayer(Node node)
	{
		if (node == null)
			return false;

		Node current = node;

		while (current != null)
		{
			if (current.IsInGroup("player"))
				return true;

			current = current.GetParent();
		}

		return false;
	}
	/*Este tambien dios sepa como*/
	private Node2D GetPlayerNode(Node node)
	{
		if (node == null)
			return player;

		Node current = node;

		while (current != null)
		{
			if (current.IsInGroup("player") && current is Node2D node2D)
				return node2D;

			current = current.GetParent();
		}

		return player;
	}
	//No funcional
	private void LookAtPlayer()
	{
		if (player == null || enemy == null)
			return;

		float direction = player.GlobalPosition.X - enemy.GlobalPosition.X;

		if (direction < 0)
		{
			if (animatedSprite != null)
			{
				animatedSprite.FlipH = false;
			}

			if (hitbox != null)
			{
				hitbox.Position = new Vector2(-originalHitboxX, hitbox.Position.Y);
			}
		}
		else
		{
			if (animatedSprite != null)
			{
				animatedSprite.FlipH = true;
			}

			if (hitbox != null)
			{
				hitbox.Position = new Vector2(originalHitboxX, hitbox.Position.Y);
			}
		}
	}
}
